using Optiplant.Core.Exceptions.Base;

namespace semillero_catalogo_api.Shared.Exceptions;

/// <summary>
/// Clase base de todos los errores de negocio del catálogo.
/// Hereda de BusinessRuleException (de Optiplant) y le agrega el código HTTP con que se debe responder (404, 409, 422…).
/// </summary>
public abstract class ReglaCatalogoException : BusinessRuleException
{
    public int CodigoHttp { get; }

    protected ReglaCatalogoException(string mensaje, string codigoError, int codigoHttp)
        : base(mensaje, codigoError)
    {
        CodigoHttp = codigoHttp;
    }
}
