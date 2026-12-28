# syntax=docker/dockerfile:1.7
#
# Hardened multi-stage Dockerfile for semillero_catalogo_api (ASP.NET Core 10 + Optiplant.Core).
#
# Security baseline:
#   - Runs as non-root user "app" (UID 1654, provided by Microsoft base image)
#   - No package managers / no build tools in the final image
#   - HEALTHCHECK via curl against /health/live (ASP.NET Core health checks)
#   - Secrets (NuGet PAT, JWT_SECRET_KEY) injected via env or BuildKit secrets
#
# Runtime flags (apply in `docker run`, docker-compose or K8s SecurityContext):
#   --read-only --tmpfs /tmp:rw,noexec,nosuid,size=64m
#   --security-opt=no-new-privileges:true
#   --cap-drop=ALL
#   --user 1654:1654
#

############################
# Stage 1: restore + build
############################
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files first for layer caching on restore
COPY ["semillero-catalogo-api.csproj", "."]
COPY ["nuget.config", "."]

# NuGet PAT is injected as a BuildKit secret so it never lands in an image layer.
# Provide it at build time:
#   DOCKER_BUILDKIT=1 docker build --secret id=nuget_pat,env=OPC_NUGET_PAT -t opc-backend .
RUN --mount=type=secret,id=nuget_pat \
    if [ ! -f /run/secrets/nuget_pat ]; then \
        echo "ERROR: BuildKit secret 'nuget_pat' is missing. Rebuild with --secret id=nuget_pat,env=OPC_NUGET_PAT" >&2; \
        exit 1; \
    fi && \
    PAT=$(cat /run/secrets/nuget_pat) && \
    dotnet nuget update source OptiplantCore \
        --username general@opc.com.co \
        --password "$PAT" \
        --store-password-in-clear-text \
        --configfile nuget.config && \
    dotnet restore "./semillero-catalogo-api.csproj" --configfile nuget.config && \
    rm -f nuget.config

COPY . .
RUN dotnet publish "./semillero-catalogo-api.csproj" \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    /p:UseAppHost=false

############################
# Stage 2: runtime (non-chiseled to allow HEALTHCHECK via curl)
############################
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

LABEL org.opencontainers.image.title="semillero_catalogo_api"
LABEL org.opencontainers.image.vendor="Optiplant"
LABEL org.opencontainers.image.source="https://dev.azure.com/aks-opc"
LABEL org.opencontainers.image.description="ASP.NET Core 10 backend built on Optiplant.Core"

# Install curl for HEALTHCHECK, then remove apt lists.
# The final image keeps only curl + ca-certificates beyond the base runtime.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ca-certificates \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build --chown=app:app /app/publish .
# Script de arranque: convierte los secrets de Swarm (/run/secrets/*) en variables de entorno. Ver scripts/docker-entrypoint.sh.
COPY --from=build --chown=app:app --chmod=755 /src/scripts/docker-entrypoint.sh /app/docker-entrypoint.sh

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_EnableDiagnostics=0 \
    DOTNET_GCConserveMemory=7 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

EXPOSE 8080

# Switch to the non-root "app" user (UID 1654) already present in the base image.
USER app

HEALTHCHECK --interval=30s --timeout=3s --start-period=15s --retries=3 \
    CMD curl -fsS http://localhost:8080/health/live || exit 1

ENTRYPOINT ["/app/docker-entrypoint.sh"]
