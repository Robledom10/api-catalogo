using Microsoft.Extensions.DependencyInjection.Extensions;
using semillero_catalogo_api.Features.Resenas.Interfaces;
using semillero_catalogo_api.Features.Resenas.Services;

namespace semillero_catalogo_api.Features.Resenas;

public static class ResenasExtensions
{
    public static IServiceCollection AddResenasFeature(this IServiceCollection services)
    {
        services.TryAddScoped<IResenaService, ResenaService>();
        return services;
    }
}
