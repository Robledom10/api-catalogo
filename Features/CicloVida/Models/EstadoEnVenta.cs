using semillero_catalogo_api.Features.CicloVida.Exceptions;
using semillero_catalogo_api.Shared;

namespace semillero_catalogo_api.Features.CicloVida.Models;

/// <summary>En venta: solo se puede retirar. Descontinuar tiene su propio error, porque primero hay que retirarlo.</summary>
public sealed class EstadoEnVenta : EstadoProducto
{
    public override string Nombre
    {
        get { return EstadosProducto.EnVenta; }
    }

    public override IReadOnlyList<string> TransicionesPermitidas
    {
        get { return new List<string> { EstadosProducto.FueraDeVenta }; }
    }

    public override EstadoProducto Retirar()
    {
        return new EstadoFueraDeVenta();
    }

    public override EstadoProducto Descontinuar()
    {
        throw new ProductoEnVentaException();
    }
}
