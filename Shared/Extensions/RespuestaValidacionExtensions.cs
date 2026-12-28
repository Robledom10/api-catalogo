using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Optiplant.Core.Context.Accessors;
using Optiplant.Core.Services.Response;
using semillero_catalogo_api.Shared.Middleware;

namespace semillero_catalogo_api.Shared.Extensions;

/// <summary>
/// Hace que los errores 400 (datos mal enviados: fecha inválida, falta un campo, falta un header…)
/// usen el mismo formato de respuesta que el resto de la API (success, message, errors._code),
/// en vez del formato ProblemDetails que trae ASP.NET.
/// </summary>
public static class RespuestaValidacionExtensions
{
    public const string CodigoDatosInvalidos = "DATOS_INVALIDOS";

    public static IServiceCollection AddRespuestaValidacion(this IServiceCollection services)
    {
        services.Configure<ApiBehaviorOptions>(opciones =>
        {
            opciones.InvalidModelStateResponseFactory = contexto =>
            {
                Dictionary<string, string[]> errores = new Dictionary<string, string[]>();
                errores[ReglaNegocioMiddleware.ClaveCodigo] = new string[] { CodigoDatosInvalidos };

                // Un campo por cada dato con error, con sus mensajes. Ejemplo: errors.fecha = ["La fecha debe estar entre…"].
                foreach (KeyValuePair<string, ModelStateEntry> campo in contexto.ModelState)
                {
                    if (campo.Value.Errors.Count == 0)
                    {
                        continue;
                    }

                    List<string> mensajes = new List<string>();
                    foreach (ModelError error in campo.Value.Errors)
                    {
                        mensajes.Add(error.ErrorMessage);
                    }

                    errores[campo.Key] = mensajes.ToArray();
                }

                string? idCorrelacion = contexto.HttpContext.RequestServices
                    .GetRequiredService<ICorrelationIdAccessor>().CorrelationId;

                object cuerpo = Results<object>.ValidationError(errores, "La petición tiene datos inválidos.", idCorrelacion ?? string.Empty);
                return new BadRequestObjectResult(cuerpo);
            };
        });

        return services;
    }
}
