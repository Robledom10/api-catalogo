namespace semillero_catalogo_api.Features.Resenas.Dtos;

/// <summary>Una barra de la distribución: cuántas reseñas tienen esa cantidad de estrellas.</summary>
public sealed class EstrellasDto
{
    public int Estrellas { get; set; }
    public int Cantidad { get; set; }

    /// <summary>Qué parte del total son, en porcentaje. Ejemplo: 1 de 4 reseñas → 25.</summary>
    public decimal Porcentaje { get; set; }
}
