using System.Data.Common;
using Optiplant.Core.Context.Factories;
using Optiplant.Core.Context.Interfaces;
using Optiplant.Core.Services.DataAccess;
using semillero_catalogo_api.Features.Precios.Dtos;
using semillero_catalogo_api.Features.Precios.Handlers;
using semillero_catalogo_api.Features.Precios.Interfaces;
using semillero_catalogo_api.Features.Precios.Models;
using semillero_catalogo_api.Features.Precios.Queries;
using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Services;

/// <summary>El cambio de precio real: valida con la cadena de reglas y guarda en la base. No sabe nada de Idempotency-Key.</summary>
public sealed class CambioPrecioService : ICambioPrecioService
{
    private readonly IDatabaseContext _contexto;

    public CambioPrecioService(IDatabaseContextFactory fabricaContexto)
    {
        _contexto = fabricaContexto.Create();
    }

    // claveIdempotencia no se usa aquí: la usa el decorador CambioPrecioIdempotente antes de llamar a este método.
    public CambioPrecioResponseDto CambiarPrecio(int productoId, CambioPrecioRequestDto solicitud, string claveIdempotencia)
    {
        return Procesar(productoId, solicitud, true);
    }

    public CambioPrecioResponseDto SimularCambio(int productoId, CambioPrecioRequestDto solicitud)
    {
        return Procesar(productoId, solicitud, false);
    }

    /// <summary>
    /// Los pasos de un cambio de precio. Con guardar = false (simulación) hace las mismas validaciones
    /// pero no escribe nada: la transacción se deshace sola al salir sin Commit.
    /// </summary>
    private CambioPrecioResponseDto Procesar(int productoId, CambioPrecioRequestDto solicitud, bool guardar)
    {
        // DateTime.Today trae la zona horaria del servidor (sale como "-05:00" en el JSON). Se le quita.
        DateTime hoy = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Unspecified);

        // Sin fecha, el precio empieza hoy.
        DateTime desde = hoy;
        if (solicitud.Desde is not null)
        {
            desde = solicitud.Desde.Value.Date;
        }

        return _contexto.Execute(conexion =>
        {
            // Transacción manual: HandleTransaction envolvería las excepciones de negocio y ocultaría su código.
            using DbTransaction transaccion = conexion.BeginTransaction();

            // 1. Leer el producto bloqueándolo (ver PrecioQueries.ProductoParaCambio).
            FilaCambioPrecio producto = CargarProducto(conexion, transaccion, productoId, desde);

            // 2. Revisar las 6 reglas. La primera que no se cumpla lanza su excepción y no se llega al paso 3.
            ContextoCambioPrecio contexto = new ContextoCambioPrecio();
            contexto.Producto = producto;
            contexto.PrecioNuevo = solicitud.Precio;
            contexto.Desde = desde;
            contexto.Hoy = hoy;

            ValidacionPrecio cadena = CrearCadenaDeValidaciones();
            cadena.Validar(contexto);

            CambioPrecioResponseDto respuesta = CrearRespuesta(producto, solicitud.Precio, desde, guardar);

            // En la simulación se termina aquí, sin guardar.
            if (!guardar)
            {
                return respuesta;
            }

            // 3. Cerrar el periodo vigente, abrir el nuevo y actualizar el precio del producto.
            Dictionary<string, object> parametros = new Dictionary<string, object>();
            parametros["@id"] = productoId;
            parametros["@desde"] = desde;
            parametros["@precio"] = solicitud.Precio;

            DbExecutor.Execute(conexion, PrecioQueries.CerrarPeriodoVigente, parametros, transaction: transaccion).NonQuery();
            DbExecutor.Execute(conexion, PrecioQueries.AbrirPeriodo, parametros, transaction: transaccion).NonQuery();
            DbExecutor.Execute(conexion, PrecioQueries.ActualizarPrecioActual, parametros, transaction: transaccion).NonQuery();

            // 4. Confirmar: hasta aquí nada se veía desde otras conexiones.
            transaccion.Commit();
            return respuesta;
        });
    }

    /// <summary>
    /// Arma la cadena en el orden en que se revisan las reglas.
    /// Para agregar una regla nueva: crear su clase en Handlers/ y engancharla aquí.
    /// </summary>
    private static ValidacionPrecio CrearCadenaDeValidaciones()
    {
        ValidacionPrecio primera = new ValidacionProductoTerminado();

        primera
            .Enlazar(new ValidacionProductoNoDescontinuado())
            .Enlazar(new ValidacionFechaNoFutura())
            .Enlazar(new ValidacionFechaPosterior())
            .Enlazar(new ValidacionMargenMinimo())
            .Enlazar(new ValidacionPrecioDistinto());

        return primera;
    }

    /// <summary>Lee el producto bloqueándolo. Si no existe, lanza ProductoNoEncontradoException (404).</summary>
    private static FilaCambioPrecio CargarProducto(DbConnection conexion, DbTransaction transaccion, int productoId, DateTime desde)
    {
        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@id"] = productoId;
        parametros["@fecha"] = desde;

        FilaCambioPrecio? producto = DbExecutor.Execute(conexion, PrecioQueries.ProductoParaCambio, parametros, transaction: transaccion)
            .Reader()
            .ToDto<FilaCambioPrecio>();

        if (producto is null)
        {
            throw new ProductoNoEncontradoException(productoId);
        }

        return producto;
    }

    private static CambioPrecioResponseDto CrearRespuesta(FilaCambioPrecio producto, decimal precioNuevo, DateTime desde, bool guardar)
    {
        CambioPrecioResponseDto respuesta = new CambioPrecioResponseDto();
        respuesta.ProductoId = producto.ProductoId;
        respuesta.Nombre = producto.Nombre;
        respuesta.PrecioAnterior = producto.PrecioActual;
        respuesta.PrecioNuevo = precioNuevo;
        respuesta.Desde = desde;
        respuesta.Costo = producto.Costo;
        respuesta.PrecioMinimo = ReglasPrecio.CalcularPrecioMinimo(producto.Costo, ReglasPrecio.MargenMinimoPorcentaje);
        respuesta.EsSimulacion = !guardar;

        // El periodo vigente se cierra el día antes de que empiece el nuevo.
        if (producto.TienePeriodoAbierto)
        {
            respuesta.PeriodoAnteriorHasta = desde.AddDays(-1);
        }

        return respuesta;
    }
}
