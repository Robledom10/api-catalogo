using semillero_catalogo_api.Shared;

namespace semillero_catalogo_api.Features.CicloVida.Models;

/// <summary>Descontinuado: es el final. No sobrescribe ninguna acción, así que todas lanzan TransicionInvalidaException.</summary>
public sealed class EstadoDescontinuado : EstadoProducto
{
    public override string Nombre
    {
        get { return EstadosProducto.Descontinuado; }
    }

    public override IReadOnlyList<string> TransicionesPermitidas
    {
        get { return new List<string>(); }
    }
}
