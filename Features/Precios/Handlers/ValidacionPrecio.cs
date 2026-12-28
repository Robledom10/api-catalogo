using semillero_catalogo_api.Features.Precios.Models;

namespace semillero_catalogo_api.Features.Precios.Handlers;

/// <summary>
/// Patrón Chain of Responsibility: cada regla de un cambio de precio es un eslabón de una cadena.
/// Cada eslabón revisa SU regla: si no se cumple lanza una excepción y la cadena se corta;
/// si se cumple, le pasa el turno al siguiente eslabón.
/// </summary>
public abstract class ValidacionPrecio
{
    private ValidacionPrecio? _siguiente;

    /// <summary>
    /// Engancha el siguiente eslabón y lo devuelve, para poder seguir enganchando:
    /// primera.Enlazar(segunda).Enlazar(tercera)...
    /// </summary>
    public ValidacionPrecio Enlazar(ValidacionPrecio siguiente)
    {
        _siguiente = siguiente;
        return siguiente;
    }

    /// <summary>Revisa esta regla y, si se cumple, sigue con la siguiente.</summary>
    public void Validar(ContextoCambioPrecio contexto)
    {
        Revisar(contexto);

        if (_siguiente is not null)
        {
            _siguiente.Validar(contexto);
        }
    }

    /// <summary>La regla de cada eslabón. Si no se cumple, lanza la excepción de esa regla.</summary>
    protected abstract void Revisar(ContextoCambioPrecio contexto);
}
