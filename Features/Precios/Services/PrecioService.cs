using Optiplant.Core.Context.Factories;
using Optiplant.Core.Context.Interfaces;
using Optiplant.Core.Services.DataAccess;
using semillero_catalogo_api.Features.Monedas.Dtos;
using semillero_catalogo_api.Features.Monedas.Interfaces;
using semillero_catalogo_api.Features.Precios.Dtos;
using semillero_catalogo_api.Features.Precios.Exceptions;
using semillero_catalogo_api.Features.Precios.Interfaces;
using semillero_catalogo_api.Features.Precios.Models;
using semillero_catalogo_api.Features.Precios.Queries;
using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Services;

public sealed class PrecioService : IPrecioService
{
    private readonly IDatabaseContext _contexto;
    private readonly IMonedaService _monedas;

    public PrecioService(IDatabaseContextFactory fabricaContexto, IMonedaService monedas)
    {
        _contexto = fabricaContexto.Create();
        _monedas = monedas;
    }

    public HistorialPreciosResponseDto ObtenerHistorial(int productoId)
    {
        FilaProductoPrecio producto = CargarProducto(productoId, Hoy());

        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@id"] = productoId;

        List<PeriodoPrecioDto> periodos = _contexto.Execute(conexion =>
        {
            return DbExecutor.Execute(conexion, PrecioQueries.Periodos, parametros)
                .Reader()
                .ToListDto<PeriodoPrecioDto>()
                .ToList();
        });

        HistorialPreciosResponseDto respuesta = new HistorialPreciosResponseDto();
        respuesta.ProductoId = producto.ProductoId;
        respuesta.Nombre = producto.Nombre;
        respuesta.PrecioActual = producto.Precio;
        respuesta.Periodos = periodos;
        return respuesta;
    }

    public MargenResponseDto ObtenerMargen(int productoId)
    {
        FilaProductoPrecio producto = CargarProducto(productoId, Hoy());
        ValidarQueTengaPrecio(producto);
        return CalcularMargen(producto, ReglasPrecio.MargenMinimoPorcentaje);
    }

    public ConversionPrecioResponseDto ConvertirPrecio(int productoId, string moneda, DateTime? fecha)
    {
        FilaProductoPrecio producto = CargarProducto(productoId, Hoy());
        ValidarQueTengaPrecio(producto);

        // Sin fecha se usa el precio actual. Con fecha se busca el precio que valía ese día.
        decimal precioUsd = producto.Precio;
        if (fecha is not null)
        {
            precioUsd = BuscarPrecioEnFecha(productoId, fecha.Value.Date);
        }

        // Monedas resuelve la tasa (o la anterior más reciente) y hace la conversión.
        TasaCambioResponseDto tasa = _monedas.ObtenerTasa(moneda, fecha);
        decimal precioConvertido = _monedas.Convertir(precioUsd, tasa);

        ConversionPrecioResponseDto respuesta = new ConversionPrecioResponseDto();
        respuesta.ProductoId = producto.ProductoId;
        respuesta.Nombre = producto.Nombre;
        respuesta.PrecioUsd = precioUsd;
        respuesta.Moneda = tasa.Moneda;
        respuesta.Tasa = tasa.Tasa;
        respuesta.FechaTasa = tasa.FechaTasa;
        respuesta.EsTasaAnterior = tasa.EsTasaAnterior;
        respuesta.PrecioConvertido = precioConvertido;
        if (fecha is not null)
        {
            respuesta.Fecha = fecha.Value.Date;
        }

        return respuesta;
    }

    public List<MargenResponseDto> ObtenerAlertasMargen(decimal porcentaje)
    {
        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@fecha"] = Hoy();

        IReadOnlyList<FilaProductoPrecio> productos = _contexto.Execute(conexion =>
        {
            return DbExecutor.Execute(conexion, PrecioQueries.ProductosEnVenta, parametros)
                .Reader()
                .ToListDto<FilaProductoPrecio>();
        });

        // Se calcula el margen de cada producto y solo se guardan los que no lo cumplen.
        List<MargenResponseDto> alertas = new List<MargenResponseDto>();
        foreach (FilaProductoPrecio producto in productos)
        {
            MargenResponseDto margen = CalcularMargen(producto, porcentaje);
            if (!margen.CumpleMargen)
            {
                alertas.Add(margen);
            }
        }

        return alertas;
    }

    /// <summary>Lee el producto con su costo vigente en la fecha. Si no existe, lanza ProductoNoEncontradoException (404).</summary>
    private FilaProductoPrecio CargarProducto(int productoId, DateTime fecha)
    {
        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@id"] = productoId;
        parametros["@fecha"] = fecha;

        FilaProductoPrecio? producto = _contexto.Execute(conexion =>
        {
            return DbExecutor.Execute(conexion, PrecioQueries.Producto, parametros)
                .Reader()
                .ToDto<FilaProductoPrecio>();
        });

        if (producto is null)
        {
            throw new ProductoNoEncontradoException(productoId);
        }

        return producto;
    }

    /// <summary>Busca el precio que valía el producto en la fecha. Si no había, lanza PrecioNoDisponibleException (422).</summary>
    private decimal BuscarPrecioEnFecha(int productoId, DateTime fecha)
    {
        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@id"] = productoId;
        parametros["@fecha"] = fecha;

        decimal? precio = _contexto.Execute(conexion =>
        {
            return DbExecutor.Execute(conexion, PrecioQueries.PrecioEnFecha, parametros)
                .Scalar<decimal?>();
        });

        if (precio is null)
        {
            throw new PrecioNoDisponibleException(productoId, fecha);
        }

        return precio.Value;
    }

    /// <summary>Regla de negocio: solo los productos terminados tienen precio.</summary>
    private static void ValidarQueTengaPrecio(FilaProductoPrecio producto)
    {
        if (!producto.EsTerminado)
        {
            throw new ProductoSinPrecioException(producto.ProductoId);
        }
    }

    /// <summary>Compara el precio con el costo más el porcentaje.</summary>
    private static MargenResponseDto CalcularMargen(FilaProductoPrecio producto, decimal porcentaje)
    {
        decimal precioMinimo = ReglasPrecio.CalcularPrecioMinimo(producto.Costo, porcentaje);

        // Margen = cuánto se gana sobre el costo. Costo 100 y precio 130 → (130 - 100) / 100 * 100 = 30 %.
        decimal margenPorcentaje = 0;
        if (producto.Costo > 0)
        {
            margenPorcentaje = Math.Round((producto.Precio - producto.Costo) / producto.Costo * 100, 2);
        }

        MargenResponseDto margen = new MargenResponseDto();
        margen.ProductoId = producto.ProductoId;
        margen.Nombre = producto.Nombre;
        margen.Precio = producto.Precio;
        margen.Costo = producto.Costo;
        margen.PrecioMinimo = precioMinimo;
        margen.MargenPorcentaje = margenPorcentaje;
        margen.CumpleMargen = producto.Precio >= precioMinimo;
        return margen;
    }

    /// <summary>Hoy, sin hora y sin zona horaria.</summary>
    private static DateTime Hoy()
    {
        return DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Unspecified);
    }
}
