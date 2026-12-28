namespace semillero_catalogo_api.Features.Catalogo.Dtos;

/// <summary>Cuántos modelos tienen descripción en un idioma, comparado con los que la tienen en inglés.</summary>
public sealed class CoberturaIdiomaDto
{
    public string Idioma { get; set; } = default!;
    public string Nombre { get; set; } = default!;
    public int ModelosTraducidos { get; set; }
    public int TotalModelos { get; set; }

    /// <summary>ModelosTraducidos / TotalModelos en porcentaje, con 2 decimales.</summary>
    public decimal Porcentaje { get; set; }
}
