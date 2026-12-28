using semillero_catalogo_api.Features.Catalogo.Dtos;

namespace semillero_catalogo_api.Features.Catalogo.Models;

/// <summary>
/// Patrón Composite: cualquier punto del árbol (catálogo, categoría, subcategoría, modelo o producto) es un NodoCatalogo.
/// Quien lo usa le pregunta lo mismo a todos —cuántos hay en venta, precio mínimo y máximo— sin saber si es una hoja
/// (HojaProducto, que ya tiene los números) o un grupo (GrupoCatalogo, que se los pregunta a sus hijos).
/// </summary>
public abstract class NodoCatalogo
{
    public int Id { get; private set; }
    public string Nombre { get; private set; }
    public string Nivel { get; private set; }

    protected NodoCatalogo(int id, string nombre, string nivel)
    {
        Id = id;
        Nombre = nombre;
        Nivel = nivel;
    }

    /// <summary>Cuántos productos en venta hay en este nodo y en todo lo que tiene debajo.</summary>
    public abstract int ContarEnVenta();

    /// <summary>El precio más bajo de los productos en venta. null si no hay ninguno en venta.</summary>
    public abstract decimal? PrecioMinimo();

    /// <summary>El precio más alto de los productos en venta. null si no hay ninguno en venta.</summary>
    public abstract decimal? PrecioMaximo();

    /// <summary>Los nodos que cuelgan de este. Una hoja no tiene hijos: devuelve una lista vacía.</summary>
    public virtual List<NodoCatalogo> ObtenerHijos()
    {
        return new List<NodoCatalogo>();
    }

    /// <summary>Convierte el nodo y todos sus hijos (recursivamente) en el DTO que va en la respuesta.</summary>
    public NodoCatalogoDto ConvertirADto()
    {
        NodoCatalogoDto dto = new NodoCatalogoDto();
        dto.Id = Id;
        dto.Nombre = Nombre;
        dto.Nivel = Nivel;
        dto.ProductosEnVenta = ContarEnVenta();
        dto.PrecioMinimo = PrecioMinimo();
        dto.PrecioMaximo = PrecioMaximo();

        foreach (NodoCatalogo hijo in ObtenerHijos())
        {
            dto.Hijos.Add(hijo.ConvertirADto());
        }

        return dto;
    }
}
