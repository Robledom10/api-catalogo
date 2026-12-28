using Microsoft.Extensions.DependencyInjection.Extensions;
using semillero_catalogo_api.Features.Monedas.Interfaces;
using semillero_catalogo_api.Features.Monedas.Services;

namespace semillero_catalogo_api.Features.Monedas;

public static class MonedasExtensions
{
    public static IServiceCollection AddMonedasFeature(this IServiceCollection services)
    {
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IEstrategiaTasa, EstrategiaTasaBase>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IEstrategiaTasa, EstrategiaTasaHistorica>());

        services.TryAddScoped<IMonedaService, MonedaService>();
        return services;
    }
}
