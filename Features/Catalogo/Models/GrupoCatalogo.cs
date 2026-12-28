namespace semillero_catalogo_api.Features.Catalogo.Models;

/// <summary>
/// Nodo con hijos: el catálogo, una categoría, una subcategoría o un modelo.
/// No guarda números propios: los calcula preguntándole a cada hijo, y el hijo hace lo mismo con los suyos.
/// </summary>
public sealed class GrupoCatalogo : NodoCatalogo
{
    private readonly List<NodoCatalogo> _hijos = new List<NodoCatalogo>();

    public GrupoCatalogo(int id, string nombre, string nivel)
        : base(id, nombre, nivel)
    {
    }

    public void Agregar(NodoCatalogo hijo)
    {
        _hijos.Add(hijo);
    }

    public override List<NodoCatalogo> ObtenerHijos()
    {
        return _hijos;
    }

    /// <summary>La suma de lo que tiene en venta cada hijo.</summary>
    public override int ContarEnVenta()
    {
        int total = 0;
        foreach (NodoCatalogo hijo in _hijos)
        {
            total = total + hijo.ContarEnVenta();
        }

        return total;
    }

    /// <summary>El menor de los mínimos de los hijos. Los hijos sin productos en venta (null) no cuentan.</summary>
    public override decimal? PrecioMinimo()
    {
        decimal? minimo = null;
        foreach (NodoCatalogo hijo in _hijos)
        {
            decimal? delHijo = hijo.PrecioMinimo();
            if (delHijo is not null)
            {
                if (minimo is null || delHijo.Value < minimo.Value)
                {
                    minimo = delHijo;
                }
            }
        }

        return minimo;
    }

    /// <summary>El mayor de los máximos de los hijos. Los hijos sin productos en venta (null) no cuentan.</summary>
    public override decimal? PrecioMaximo()
    {
        decimal? maximo = null;
        foreach (NodoCatalogo hijo in _hijos)
        {
            decimal? delHijo = hijo.PrecioMaximo();
            if (delHijo is not null)
            {
                if (maximo is null || delHijo.Value > maximo.Value)
                {
                    maximo = delHijo;
                }
            }
        }

        return maximo;
    }
}
