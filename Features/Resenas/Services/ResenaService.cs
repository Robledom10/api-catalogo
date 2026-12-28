using System.Data.Common;
using Optiplant.Core.Context.Factories;
using Optiplant.Core.Context.Interfaces;
using Optiplant.Core.Services.DataAccess;
using semillero_catalogo_api.Features.Resenas.Dtos;
using semillero_catalogo_api.Features.Resenas.Exceptions;
using semillero_catalogo_api.Features.Resenas.Interfaces;
using semillero_catalogo_api.Features.Resenas.Models;
using semillero_catalogo_api.Features.Resenas.Queries;
using semillero_catalogo_api.Shared;
using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Resenas.Services;

public sealed class ResenaService : IResenaService
{
    private readonly IDatabaseContext _contexto;

    public ResenaService(IDatabaseContextFactory fabricaContexto)
    {
        _contexto = fabricaContexto.Create();
    }

    public ResenaResponseDto Crear(int productoId, CrearResenaRequestDto solicitud)
    {
        // "Ana@Correo.com " y "ana@correo.com" son el mismo email: se guarda sin espacios y en minúsculas.
        string email = solicitud.Email.Trim().ToLowerInvariant();

        return _contexto.Execute(conexion =>
        {
            using DbTransaction transaccion = conexion.BeginTransaction();

            // 1. El producto debe existir y estar en venta. Se lee bloqueándolo (ver ResenaQueries.ProductoParaResena).
            FilaProductoResena producto = CargarProducto(conexion, transaccion, ResenaQueries.ProductoParaResena, productoId);

            string estado = EstadosProducto.Desde(producto.FinVenta, producto.FechaDescontinuacion);
            if (estado != EstadosProducto.EnVenta)
            {
                throw new ProductoNoEnVentaException(productoId, estado);
            }

            // 2. Una sola reseña por email y producto.
            Dictionary<string, object> parametrosExiste = new Dictionary<string, object>();
            parametrosExiste["@id"] = productoId;
            parametrosExiste["@email"] = email;

            int existe = DbExecutor.Execute(conexion, ResenaQueries.ExisteResena, parametrosExiste, transaction: transaccion)
                .Scalar<int>();
            if (existe > 0)
            {
                throw new ResenaDuplicadaException(productoId);
            }

            // 3. Guardar.
            Dictionary<string, object> parametros = new Dictionary<string, object>();
            parametros["@id"] = productoId;
            parametros["@nombre"] = solicitud.Nombre.Trim();
            parametros["@email"] = email;
            parametros["@calificacion"] = solicitud.Calificacion;
            parametros["@comentario"] = DBNull.Value;
            if (!string.IsNullOrWhiteSpace(solicitud.Comentario))
            {
                parametros["@comentario"] = solicitud.Comentario.Trim();
            }

            ResenaResponseDto? creada = DbExecutor.Execute(conexion, ResenaQueries.Crear, parametros, transaction: transaccion)
                .Reader()
                .ToDto<ResenaResponseDto>();

            if (creada is null)
            {
                // No debería pasar: el INSERT siempre devuelve la fila creada (OUTPUT INSERTED).
                throw new InvalidOperationException("No se pudo leer la reseña recién creada.");
            }

            // 4. Confirmar.
            transaccion.Commit();
            return creada;
        });
    }

    public List<ResenaResponseDto> ListarPorProducto(int productoId)
    {
        return _contexto.Execute(conexion =>
        {
            // Primero se revisa que el producto exista, para responder 404 y no una lista vacía.
            CargarProducto(conexion, null, ResenaQueries.Producto, productoId);

            Dictionary<string, object> parametros = new Dictionary<string, object>();
            parametros["@id"] = productoId;

            return DbExecutor.Execute(conexion, ResenaQueries.PorProducto, parametros)
                .Reader()
                .ToListDto<ResenaResponseDto>()
                .ToList();
        });
    }

    public ResumenResenasResponseDto ObtenerResumen(int productoId)
    {
        return _contexto.Execute(conexion =>
        {
            FilaProductoResena producto = CargarProducto(conexion, null, ResenaQueries.Producto, productoId);

            Dictionary<string, object> parametros = new Dictionary<string, object>();
            parametros["@id"] = productoId;

            IReadOnlyList<FilaConteoEstrellas> conteos = DbExecutor.Execute(conexion, ResenaQueries.ConteoPorEstrellas, parametros)
                .Reader()
                .ToListDto<FilaConteoEstrellas>();

            return CrearResumen(producto, conteos);
        });
    }

    public List<ProductoValoradoDto> ObtenerMejorValorados(int top, int minimo)
    {
        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@top"] = top;
        parametros["@minimo"] = minimo;

        return _contexto.Execute(conexion =>
        {
            return DbExecutor.Execute(conexion, ResenaQueries.MejorValorados, parametros)
                .Reader()
                .ToListDto<ProductoValoradoDto>()
                .ToList();
        });
    }

    /// <summary>Lee el producto. Si no existe, lanza ProductoNoEncontradoException (404).</summary>
    private static FilaProductoResena CargarProducto(DbConnection conexion, DbTransaction? transaccion, string consulta, int productoId)
    {
        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@id"] = productoId;

        FilaProductoResena? producto = DbExecutor.Execute(conexion, consulta, parametros, transaction: transaccion)
            .Reader()
            .ToDto<FilaProductoResena>();

        if (producto is null)
        {
            throw new ProductoNoEncontradoException(productoId);
        }

        return producto;
    }

    /// <summary>
    /// Arma el promedio y la distribución a partir del conteo por estrellas.
    /// Ejemplo: 1 reseña de 4 y 1 de 2 → total 2, promedio (4 + 2) / 2 = 3, y 50 % en 4 y en 2 estrellas.
    /// </summary>
    private static ResumenResenasResponseDto CrearResumen(FilaProductoResena producto, IReadOnlyList<FilaConteoEstrellas> conteos)
    {
        int total = 0;
        int sumaEstrellas = 0;
        foreach (FilaConteoEstrellas conteo in conteos)
        {
            total = total + conteo.Cantidad;
            sumaEstrellas = sumaEstrellas + conteo.Calificacion * conteo.Cantidad;
        }

        decimal promedio = 0;
        if (total > 0)
        {
            promedio = Math.Round((decimal)sumaEstrellas / total, 2);
        }

        // De 5 a 1 estrellas, también las que no tienen reseñas (cantidad 0).
        List<EstrellasDto> distribucion = new List<EstrellasDto>();
        for (int estrellas = 5; estrellas >= 1; estrellas--)
        {
            int cantidad = 0;
            foreach (FilaConteoEstrellas conteo in conteos)
            {
                if (conteo.Calificacion == estrellas)
                {
                    cantidad = conteo.Cantidad;
                }
            }

            decimal porcentaje = 0;
            if (total > 0)
            {
                porcentaje = Math.Round((decimal)cantidad * 100 / total, 2);
            }

            EstrellasDto barra = new EstrellasDto();
            barra.Estrellas = estrellas;
            barra.Cantidad = cantidad;
            barra.Porcentaje = porcentaje;
            distribucion.Add(barra);
        }

        ResumenResenasResponseDto resumen = new ResumenResenasResponseDto();
        resumen.ProductoId = producto.ProductoId;
        resumen.Nombre = producto.Nombre;
        resumen.Total = total;
        resumen.Promedio = promedio;
        resumen.Distribucion = distribucion;
        return resumen;
    }
}
