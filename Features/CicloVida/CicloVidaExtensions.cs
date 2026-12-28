using Microsoft.Extensions.DependencyInjection.Extensions;
using semillero_catalogo_api.Features.CicloVida.Interfaces;
using semillero_catalogo_api.Features.CicloVida.Services;

namespace semillero_catalogo_api.Features.CicloVida;

public static class CicloVidaExtensions
{
    public static IServiceCollection AddCicloVidaFeature(this IServiceCollection services)
    {
        services.TryAddScoped<ICicloVidaService, CicloVidaService>();
        return services;
    }
}
