using Microsoft.Extensions.DependencyInjection.Extensions;
using Optiplant.Core.Services.Redis.Extensions;
using Optiplant.Core.Services.Redis.Interfaces;
using semillero_catalogo_api.Features.Precios.Interfaces;
using semillero_catalogo_api.Features.Precios.Services;

namespace semillero_catalogo_api.Features.Precios;

public static class PreciosExtensions
{
    public static IServiceCollection AddPreciosFeature(this IServiceCollection services)
    {
        services.AddRedisServices();

        services.TryAddScoped<IPrecioService, PrecioService>();

        // Decorator: el servicio real se registra por su clase...
        services.TryAddScoped<CambioPrecioService>();

        // ...y quien pida ICambioPrecioService recibe el decorador, que por dentro tiene al servicio real.
        services.TryAddScoped<ICambioPrecioService>(proveedor =>
        {
            CambioPrecioService servicioReal = proveedor.GetRequiredService<CambioPrecioService>();
            IRedisCacheStore redis = proveedor.GetRequiredService<IRedisCacheStore>();
            return new CambioPrecioIdempotente(servicioReal, redis);
        });

        return services;
    }
}
