# ADR: Docker Swarm sobre Docker Desktop

- **Estado:** Aceptada
- **Fecha:** 2026-12-27
- **Decidido por:** Autor del proyecto
- **Etiquetas:** infraestructura, docker, swarm

## Contexto

El reto pide desplegar la API en Docker Swarm (stack `semillero`, servicio `api`, 3 réplicas y luego 5). En el PC de
desarrollo hay dos motores Docker: el Docker nativo de Linux (contexto `default`, donde corre Portainer) y Docker
Desktop (contexto `desktop-linux`), que es el contexto activo.

La base AdventureWorks corre en un SQL Server instalado en el PC, fuera de Docker.

## Decisión

Monté el Swarm en **Docker Desktop**, porque es el contexto que uso en el día a día.

Consecuencias técnicas de esa elección:

- La imagen `semillero-catalogo-api:1.0` se construye en el contexto `desktop-linux`. Con un solo nodo, Swarm usa la
  imagen local y no necesita un registro.
- Desde los contenedores, el SQL Server del PC se alcanza con `host.docker.internal,1433`. `172.17.0.1`, que sirve en
  el Docker nativo, aquí no responde.

## Alternativas consideradas

- **Docker nativo (`default`).** Funciona igual, pero no es el contexto activo y el SQL Server se alcanza por otra IP.
- **SQL Server en un contenedor del stack.** Habría que restaurar AdventureWorks dentro de un volumen. Se descartó por
  el plazo de entrega.

## Consecuencias

- La cadena de conexión que se guarda en el secret `catalogo_db` usa `Server=host.docker.internal,1433`.
- Los comandos `docker build`, `docker secret create` y `docker stack deploy` se corren con el contexto
  `desktop-linux` activo (`docker context use desktop-linux`).

## Referencias

- [docker-stack.yml](../../docker-stack.yml)
- [scripts/docker-entrypoint.sh](../../scripts/docker-entrypoint.sh)
