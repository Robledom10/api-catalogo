using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Resenas.Exceptions;

/// <summary>Ya hay una reseña de ese email para ese producto: solo se permite una. Se responde 409.</summary>
public sealed class ResenaDuplicadaException : ReglaCatalogoException
{
    public const string Codigo = "RESENA_DUPLICADA";

    public ResenaDuplicadaException(int productoId)
        : base($"Ese email ya tiene una reseña del producto {productoId}.", Codigo, StatusCodes.Status409Conflict)
    {
    }
}
