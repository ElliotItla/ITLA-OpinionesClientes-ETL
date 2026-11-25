namespace OpinionesClientes.Domain.Entidades;

/// <summary>Resultado de cargar una dimensión: filas preparadas, insertadas, actualizadas y tiempo.</summary>
public record ResultadoCarga(
    string Dimension,
    int Leidas,
    int Insertadas,
    int Actualizadas,
    TimeSpan Duracion,
    string? Error = null)
{
    public bool Exitoso => Error is null;
    public int SinCambios => Leidas - Insertadas - Actualizadas;
}
