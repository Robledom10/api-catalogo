using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.CicloVida.Exceptions;

/// <summary>El estado actual no permite pasar al estado pedido. Se responde 409.</summary>
public sealed class TransicionInvalidaException : ReglaCatalogoException
{
    public const string Codigo = "TRANSICION_INVALIDA";

    public TransicionInvalidaException(string actual, string destino)
        : base($"Un producto en estado {actual} no puede pasar a {destino}.", Codigo, StatusCodes.Status409Conflict)
    {
    }
}
