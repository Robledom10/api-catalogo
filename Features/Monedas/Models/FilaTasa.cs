namespace semillero_catalogo_api.Features.Monedas.Models;

/// <summary>Fila que devuelve <c>MonedaQueries.TasaDelDiaOAnterior</c>.</summary>
public sealed class FilaTasa
{
    public decimal Tasa { get; set; }
    public DateTime FechaTasa { get; set; }
}
