using Optiplant.Core.Exceptions.Base;

namespace semillero_catalogo_api.Features.Resenas.Exceptions;

/// <summary>
/// La base no devolvió la reseña que se acababa de guardar.
/// Hereda de AppException y no de ReglaCatalogoException porque es una falla interna, no una regla que el cliente incumplió.
/// </summary>
public sealed class ResenaNoCreadaException : AppException
{
    public const string Codigo = "RESENA_NO_CREADA";

    public ResenaNoCreadaException(int productoId)
        : base($"No se pudo leer la reseña recién creada del producto {productoId}.", Codigo)
    {
    }
}
