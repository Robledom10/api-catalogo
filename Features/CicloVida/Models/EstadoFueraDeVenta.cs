using semillero_catalogo_api.Shared;

namespace semillero_catalogo_api.Features.CicloVida.Models;

/// <summary>Fuera de venta: puede volver a la venta o descontinuarse. No puede retirarse otra vez.</summary>
public sealed class EstadoFueraDeVenta : EstadoProducto
{
    public override string Nombre
    {
        get { return EstadosProducto.FueraDeVenta; }
    }

    public override IReadOnlyList<string> TransicionesPermitidas
    {
        get { return new List<string> { EstadosProducto.EnVenta, EstadosProducto.Descontinuado }; }
    }

    public override EstadoProducto Reingresar()
    {
        return new EstadoEnVenta();
    }

    public override EstadoProducto Descontinuar()
    {
        return new EstadoDescontinuado();
    }
}
