using semillero_catalogo_api.Features.CicloVida.Exceptions;
using semillero_catalogo_api.Shared;

namespace semillero_catalogo_api.Features.CicloVida.Models;

/// <summary>
/// Patrón State: cada estado es una clase hija de esta.
/// Aquí todas las acciones están prohibidas (lanzan excepción);
/// cada estado sobrescribe (override) solo las que sí permite.
/// </summary>
public abstract class EstadoProducto
{
    public abstract string Nombre { get; }

    public abstract IReadOnlyList<string> TransicionesPermitidas { get; }

    public virtual EstadoProducto Retirar()
    {
        throw new TransicionInvalidaException(Nombre, EstadosProducto.FueraDeVenta);
    }

    public virtual EstadoProducto Reingresar()
    {
        throw new TransicionInvalidaException(Nombre, EstadosProducto.EnVenta);
    }

    public virtual EstadoProducto Descontinuar()
    {
        throw new TransicionInvalidaException(Nombre, EstadosProducto.Descontinuado);
    }

    /// <summary>Crea la clase de estado que corresponde a las fechas de la fila.</summary>
    public static EstadoProducto Desde(FilaCicloVida fila)
    {
        string estado = EstadosProducto.Desde(fila.FinVenta, fila.FechaDescontinuacion);

        if (estado == EstadosProducto.EnVenta)
        {
            return new EstadoEnVenta();
        }

        if (estado == EstadosProducto.FueraDeVenta)
        {
            return new EstadoFueraDeVenta();
        }

        return new EstadoDescontinuado();
    }
}
