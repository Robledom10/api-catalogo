using semillero_catalogo_api.Features.Precios.Dtos;

namespace semillero_catalogo_api.Features.Precios.Interfaces;

/// <summary>Consultas de precios: solo leen, no cambian nada.</summary>
public interface IPrecioService
{
    /// <summary>Precio actual y todos los periodos de precio del producto.</summary>
    HistorialPreciosResponseDto ObtenerHistorial(int productoId);

    /// <summary>Compara el precio actual con el costo de hoy.</summary>
    MargenResponseDto ObtenerMargen(int productoId);

    /// <summary>Precio del producto en la fecha (o el actual) convertido a otra moneda.</summary>
    ConversionPrecioResponseDto ConvertirPrecio(int productoId, string moneda, DateTime? fecha);

    /// <summary>Productos en venta cuyo precio está por debajo del costo más el porcentaje.</summary>
    List<MargenResponseDto> ObtenerAlertasMargen(decimal porcentaje);
}
