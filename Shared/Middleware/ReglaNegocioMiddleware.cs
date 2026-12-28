using System.Text.Json;
using Optiplant.Core.Context.Accessors;
using Optiplant.Core.Exceptions.Base;
using Optiplant.Core.Services.Response;
using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Shared.Middleware;

/// <summary>
/// Convierte una regla de negocio incumplida en una respuesta con su código HTTP y su código de error.
/// Sin esto, el middleware global de Optiplant respondería 200 "Error inesperado".
/// </summary>
public sealed class ReglaNegocioMiddleware
{
    public const string ClaveCodigo = "_code";

    private static readonly JsonSerializerOptions OpcionesJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _siguiente;

    public ReglaNegocioMiddleware(RequestDelegate siguiente)
    {
        _siguiente = siguiente;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await _siguiente(contexto);
        }
        catch (BusinessRuleException regla)
        {
            string codigoError = regla.ErrorCode ?? "REGLA_DE_NEGOCIO";
            Dictionary<string, string[]> errores = new Dictionary<string, string[]>();
            errores[ClaveCodigo] = new string[] { codigoError };

            string? idCorrelacion = contexto.RequestServices.GetRequiredService<ICorrelationIdAccessor>().CorrelationId;

            // Por defecto se responde 422. Si es una regla nuestra, se usa el código HTTP que trae (404, 409…).
            int codigoHttp = StatusCodes.Status422UnprocessableEntity;
            if (regla is ReglaCatalogoException reglaCatalogo)
            {
                codigoHttp = reglaCatalogo.CodigoHttp;
            }

            contexto.Response.StatusCode = codigoHttp;
            await contexto.Response.WriteAsJsonAsync(
                Results<object>.ValidationError(errores, regla.Message, idCorrelacion ?? string.Empty), OpcionesJson, contexto.RequestAborted
            );
        }
    }
}
