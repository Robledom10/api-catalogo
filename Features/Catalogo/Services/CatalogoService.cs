using Optiplant.Core.Context.Factories;
using Optiplant.Core.Context.Interfaces;
using Optiplant.Core.Services.DataAccess;
using semillero_catalogo_api.Features.Catalogo.Dtos;
using semillero_catalogo_api.Features.Catalogo.Exceptions;
using semillero_catalogo_api.Features.Catalogo.Interfaces;
using semillero_catalogo_api.Features.Catalogo.Models;
using semillero_catalogo_api.Features.Catalogo.Queries;
using semillero_catalogo_api.Shared;
using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Catalogo.Services;

public sealed class CatalogoService : ICatalogoService
{
    private readonly IDatabaseContext _contexto;

    public CatalogoService(IDatabaseContextFactory fabricaContexto)
    {
        _contexto = fabricaContexto.Create();
    }

    public NodoCatalogoDto ObtenerArbol()
    {
        GrupoCatalogo raiz = ConstruirArbol();
        return raiz.ConvertirADto();
    }

    public NodoCatalogoDto ObtenerCategoria(int categoriaId)
    {
        GrupoCatalogo raiz = ConstruirArbol();

        // Los hijos de la raíz son las categorías: se busca la que tiene ese id.
        foreach (NodoCatalogo categoria in raiz.ObtenerHijos())
        {
            if (categoria.Id == categoriaId)
            {
                return categoria.ConvertirADto();
            }
        }

        throw new CategoriaNoEncontradaException(categoriaId);
    }

    public ProductoCatalogoResponseDto ObtenerProducto(int productoId, string idioma)
    {
        // "ES " y "es" son el mismo idioma.
        string idiomaPedido = idioma.Trim().ToLowerInvariant();

        return _contexto.Execute(conexion =>
        {
            // 1. El idioma debe existir.
            Dictionary<string, object> parametrosIdioma = new Dictionary<string, object>();
            parametrosIdioma["@idioma"] = idiomaPedido;

            FilaIdioma? filaIdioma = DbExecutor.Execute(conexion, CatalogoQueries.Idioma, parametrosIdioma)
                .Reader()
                .ToDto<FilaIdioma>();
            if (filaIdioma is null)
            {
                throw new IdiomaNoEncontradoException(idiomaPedido);
            }

            // 2. El producto debe existir.
            Dictionary<string, object> parametrosProducto = new Dictionary<string, object>();
            parametrosProducto["@id"] = productoId;

            FilaProductoCatalogo? producto = DbExecutor.Execute(conexion, CatalogoQueries.Producto, parametrosProducto)
                .Reader()
                .ToDto<FilaProductoCatalogo>();
            if (producto is null)
            {
                throw new ProductoNoEncontradoException(productoId);
            }

            ProductoCatalogoResponseDto ficha = new ProductoCatalogoResponseDto();
            ficha.ProductoId = producto.ProductoId;
            ficha.Nombre = producto.Nombre;
            ficha.Numero = producto.Numero;
            ficha.Color = producto.Color;
            ficha.Estado = EstadosProducto.Desde(producto.FinVenta, producto.FechaDescontinuacion);
            ficha.Categoria = producto.Categoria;
            ficha.Subcategoria = producto.Subcategoria;
            ficha.Modelo = producto.Modelo;
            ficha.IdiomaSolicitado = idiomaPedido;

            // Solo los productos terminados tienen precio (los componentes tienen ListPrice = 0).
            if (producto.Terminado)
            {
                ficha.Precio = producto.Precio;
            }

            // 3. La descripción es del modelo. Sin modelo no hay descripción.
            if (producto.ModeloId is null)
            {
                return ficha;
            }

            Dictionary<string, object> parametrosDescripcion = new Dictionary<string, object>();
            parametrosDescripcion["@modelo"] = producto.ModeloId.Value;
            parametrosDescripcion["@idioma"] = idiomaPedido;
            parametrosDescripcion["@respaldo"] = Idiomas.Respaldo;

            IReadOnlyList<FilaDescripcion> descripciones = DbExecutor.Execute(conexion, CatalogoQueries.Descripciones, parametrosDescripcion)
                .Reader()
                .ToListDto<FilaDescripcion>();

            ElegirDescripcion(ficha, descripciones, idiomaPedido);
            return ficha;
        });
    }

    public List<CoberturaIdiomaDto> ObtenerCoberturaIdiomas()
    {
        IReadOnlyList<FilaIdioma> filas = _contexto.Execute(conexion =>
        {
            return DbExecutor.Execute(conexion, CatalogoQueries.Cobertura, new Dictionary<string, object>())
                .Reader()
                .ToListDto<FilaIdioma>();
        });

        // El total de referencia son los modelos que tienen descripción en inglés, el idioma base.
        int totalModelos = 0;
        foreach (FilaIdioma fila in filas)
        {
            if (fila.Idioma == Idiomas.Respaldo)
            {
                totalModelos = fila.ModelosTraducidos;
            }
        }

        List<CoberturaIdiomaDto> cobertura = new List<CoberturaIdiomaDto>();
        foreach (FilaIdioma fila in filas)
        {
            CoberturaIdiomaDto dto = new CoberturaIdiomaDto();
            dto.Idioma = fila.Idioma;
            dto.Nombre = fila.Nombre;
            dto.ModelosTraducidos = fila.ModelosTraducidos;
            dto.TotalModelos = totalModelos;
            dto.Porcentaje = 0;
            if (totalModelos > 0)
            {
                dto.Porcentaje = Math.Round((decimal)fila.ModelosTraducidos * 100 / totalModelos, 2);
            }

            cobertura.Add(dto);
        }

        return cobertura;
    }

    /// <summary>
    /// Lee los productos de la base y arma el árbol (patrón Composite):
    /// la raíz tiene categorías, cada categoría tiene subcategorías,
    /// cada subcategoría tiene modelos y cada modelo tiene productos (las hojas).
    /// </summary>
    private GrupoCatalogo ConstruirArbol()
    {
        IReadOnlyList<FilaProductoArbol> filas = _contexto.Execute(conexion =>
        {
            return DbExecutor.Execute(conexion, CatalogoQueries.ProductosDelArbol, new Dictionary<string, object>())
                .Reader()
                .ToListDto<FilaProductoArbol>();
        });

        GrupoCatalogo raiz = new GrupoCatalogo(0, "Catálogo", NivelesCatalogo.Catalogo);

        Dictionary<int, GrupoCatalogo> categorias = new Dictionary<int, GrupoCatalogo>();
        Dictionary<int, GrupoCatalogo> subcategorias = new Dictionary<int, GrupoCatalogo>();
        Dictionary<string, GrupoCatalogo> modelos = new Dictionary<string, GrupoCatalogo>();

        foreach (FilaProductoArbol fila in filas)
        {
            if (!categorias.ContainsKey(fila.CategoriaId))
            {
                GrupoCatalogo nuevaCategoria = new GrupoCatalogo(fila.CategoriaId, fila.Categoria, NivelesCatalogo.Categoria);
                categorias[fila.CategoriaId] = nuevaCategoria;
                raiz.Agregar(nuevaCategoria);
            }

            if (!subcategorias.ContainsKey(fila.SubcategoriaId))
            {
                GrupoCatalogo nuevaSubcategoria = new GrupoCatalogo(fila.SubcategoriaId, fila.Subcategoria, NivelesCatalogo.Subcategoria);
                subcategorias[fila.SubcategoriaId] = nuevaSubcategoria;
                categorias[fila.CategoriaId].Agregar(nuevaSubcategoria);
            }

            // La clave lleva también la subcategoría: si un modelo tuviera productos en dos subcategorías, saldría en ambas.
            string claveModelo = fila.SubcategoriaId + "-" + fila.ModeloId;
            if (!modelos.ContainsKey(claveModelo))
            {
                GrupoCatalogo nuevoModelo = new GrupoCatalogo(fila.ModeloId, fila.Modelo, NivelesCatalogo.Modelo);
                modelos[claveModelo] = nuevoModelo;
                subcategorias[fila.SubcategoriaId].Agregar(nuevoModelo);
            }

            string estado = EstadosProducto.Desde(fila.FinVenta, fila.FechaDescontinuacion);
            bool enVenta = estado == EstadosProducto.EnVenta;

            HojaProducto producto = new HojaProducto(fila.ProductoId, fila.Producto, enVenta, fila.Precio);
            modelos[claveModelo].Agregar(producto);
        }

        return raiz;
    }

    /// <summary>
    /// Elige la descripción: primero la del idioma pedido; si no hay, la de inglés (respaldo) y lo marca en UsoRespaldo.
    /// </summary>
    private static void ElegirDescripcion(ProductoCatalogoResponseDto ficha, IReadOnlyList<FilaDescripcion> descripciones, string idiomaPedido)
    {
        FilaDescripcion? enIdiomaPedido = null;
        FilaDescripcion? enRespaldo = null;
        foreach (FilaDescripcion descripcion in descripciones)
        {
            if (descripcion.Idioma == idiomaPedido)
            {
                enIdiomaPedido = descripcion;
            }

            if (descripcion.Idioma == Idiomas.Respaldo)
            {
                enRespaldo = descripcion;
            }
        }

        if (enIdiomaPedido is not null)
        {
            ficha.Descripcion = enIdiomaPedido.Descripcion;
            ficha.IdiomaEntregado = idiomaPedido;
            ficha.UsoRespaldo = false;
            return;
        }

        if (enRespaldo is not null)
        {
            ficha.Descripcion = enRespaldo.Descripcion;
            ficha.IdiomaEntregado = Idiomas.Respaldo;
            ficha.UsoRespaldo = true;
        }
    }
}
