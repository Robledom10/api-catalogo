namespace semillero_catalogo_api.Features.Resenas.Models;

/// <summary>Fila que devuelve ResenaQueries.ConteoPorEstrellas: cuántas reseñas hay con cada calificación.</summary>
public sealed class FilaConteoEstrellas
{
    public int Calificacion { get; set; }
    public int Cantidad { get; set; }
}
