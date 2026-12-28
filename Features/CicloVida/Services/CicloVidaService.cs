using System.Data.Common;
using Optiplant.Core.Context.Factories;
using Optiplant.Core.Context.Interfaces;
using Optiplant.Core.Services.DataAccess;
using semillero_catalogo_api.Features.CicloVida.Dtos;
using semillero_catalogo_api.Features.CicloVida.Interfaces;
using semillero_catalogo_api.Features.CicloVida.Models;
using semillero_catalogo_api.Features.CicloVida.Queries;
using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.CicloVida.Services;

public sealed class CicloVidaService : ICicloVidaService
{
    private readonly IDatabaseContext _contexto;

    public CicloVidaService(IDatabaseContextFactory fabricaContexto)
    {
        _contexto = fabricaContexto.Create();
    }

    public CicloVidaResponseDto Consultar(int productoId)
    {
        return _contexto.Execute(conexion =>
        {
            FilaCicloVida fila = Cargar(conexion, CicloVidaQueries.PorId, productoId, null);
            return CrearRespuesta(fila);
        });
    }

    // Las tres acciones hacen los mismos pasos; solo cambian la acción del estado y el UPDATE.

    public CicloVidaResponseDto Retirar(int productoId)
    {
        return Transicionar(productoId, estado => estado.Retirar(), CicloVidaQueries.Retirar);
    }

    public CicloVidaResponseDto Reingresar(int productoId)
    {
        return Transicionar(productoId, estado => estado.Reingresar(), CicloVidaQueries.Reingresar);
    }

    public CicloVidaResponseDto Descontinuar(int productoId)
    {
        return Transicionar(productoId, estado => estado.Descontinuar(), CicloVidaQueries.Descontinuar);
    }

    public IReadOnlyList<CicloVidaResumenResponseDto> Resumir()
    {
        return _contexto.Execute(conexion =>
        {
            return DbExecutor.Execute(conexion, CicloVidaQueries.Resumen)
                .Reader()
                .ToListDto<CicloVidaResumenResponseDto>();
        });
    }

    /// <summary>
    /// Pasos comunes de toda transición: bloquear el producto, preguntarle al estado si permite la acción
    /// (si no, lanza la excepción), guardar el cambio y devolver cómo quedó.
    /// </summary>
    private CicloVidaResponseDto Transicionar(int productoId, Func<EstadoProducto, EstadoProducto> accion, string actualizacion)
    {
        return _contexto.Execute(conexion =>
        {
            // Transacción manual: HandleTransaction envolvería las excepciones de negocio y ocultaría su código.
            using DbTransaction transaccion = conexion.BeginTransaction();

            // 1. Leer el producto bloqueándolo, para que otra petición no lo cambie al mismo tiempo.
            FilaCicloVida fila = Cargar(conexion, CicloVidaQueries.PorIdParaActualizar, productoId, transaccion);
            EstadoProducto estadoActual = EstadoProducto.Desde(fila);

            // 2. Preguntarle al estado. Si la acción no está permitida, aquí se lanza la excepción
            //    y no se llega al UPDATE.
            accion(estadoActual);

            // 3. Guardar el cambio en la base.
            Dictionary<string, object> parametros = new Dictionary<string, object>();
            parametros["@id"] = productoId;
            DbExecutor.Execute(conexion, actualizacion, parametros, transaction: transaccion).NonQuery();

            // 4. Leer cómo quedó y confirmar la transacción.
            FilaCicloVida actualizada = Cargar(conexion, CicloVidaQueries.PorId, productoId, transaccion);
            transaccion.Commit();

            return CrearRespuesta(actualizada);
        });
    }

    /// <summary>Lee un producto. Si no existe, lanza ProductoNoEncontradoException (404).</summary>
    private static FilaCicloVida Cargar(DbConnection conexion, string consulta, int productoId, DbTransaction? transaccion)
    {
        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@id"] = productoId;

        FilaCicloVida? fila = DbExecutor.Execute(conexion, consulta, parametros, transaction: transaccion)
            .Reader()
            .ToDto<FilaCicloVida>();

        if (fila is null)
        {
            throw new ProductoNoEncontradoException(productoId);
        }

        return fila;
    }

    private static CicloVidaResponseDto CrearRespuesta(FilaCicloVida fila)
    {
        EstadoProducto estado = EstadoProducto.Desde(fila);

        CicloVidaResponseDto respuesta = new CicloVidaResponseDto();
        respuesta.ProductoId = fila.ProductoId;
        respuesta.Nombre = fila.Nombre;
        respuesta.Estado = estado.Nombre;
        respuesta.InicioVenta = fila.InicioVenta;
        respuesta.FinVenta = fila.FinVenta;
        respuesta.FechaDescontinuacion = fila.FechaDescontinuacion;
        respuesta.TransicionesPermitidas = estado.TransicionesPermitidas;
        return respuesta;
    }
}
