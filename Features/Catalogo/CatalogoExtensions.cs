using Microsoft.Extensions.DependencyInjection.Extensions;
using semillero_catalogo_api.Features.Catalogo.Interfaces;
using semillero_catalogo_api.Features.Catalogo.Services;

namespace semillero_catalogo_api.Features.Catalogo;

public static class CatalogoExtensions
{
    public static IServiceCollection AddCatalogoFeature(this IServiceCollection services)
    {
        services.TryAddScoped<ICatalogoService, CatalogoService>();
        return services;
    }
}
