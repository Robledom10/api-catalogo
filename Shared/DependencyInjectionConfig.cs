using Microsoft.Extensions.DependencyInjection;
using semillero_catalogo_api.Features.Monedas;
using semillero_catalogo_api.Features.Precios;
using semillero_catalogo_api.Shared.Extensions;
using semillero_catalogo_api.Features.Health;
using semillero_catalogo_api.Features.CicloVida;
using semillero_catalogo_api.Features.Resenas;
using semillero_catalogo_api.Features.Catalogo;

namespace semillero_catalogo_api.Shared;

/// <summary>
/// Aggregates every feature's DI registration behind a single entry point
/// invoked from <c>Program.cs</c>. Adding a new feature is a two-step change:
///
///   1. Create <c>Features/&lt;Name&gt;/&lt;Name&gt;Extensions.cs</c> with
///      <c>public static IServiceCollection Add&lt;Name&gt;Feature(this IServiceCollection services)</c>.
///   2. Call <c>services.Add&lt;Name&gt;Feature()</c> from this method.
///
/// Do not sprinkle <c>services.AddScoped&lt;I...&gt;</c> calls here directly
/// — keep each feature self-contained inside its own folder.
/// </summary>
public static class DependencyInjectionConfig
{
    public static IServiceCollection AddCustomServices(this IServiceCollection services)
    {
        services.AddRespuestaValidacion();
        services.AddHealthFeature();
        services.AddCicloVidaFeature();
        services.AddMonedasFeature();
        services.AddPreciosFeature();
        services.AddResenasFeature();
        services.AddCatalogoFeature();
        return services;
    }
}
