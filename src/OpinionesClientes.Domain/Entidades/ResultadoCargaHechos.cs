namespace OpinionesClientes.Domain.Entidades;

/// <summary>
/// Resultado de cargar una tabla de hechos. Muestra cuánto de lo que había en staging
/// se descartó en cada filtro y cuánto se insertó realmente.
/// </summary>
public record ResultadoCargaHechos(
    string Tabla,
    int FilasStaging,           // filas totales en stg.Opiniones
    int DuplicadasStaging,      // la misma opinión extraída en varias ejecuciones
    int Rechazadas,             // no pasaron las validaciones
    int YaCargadas,             // ya estaban en la tabla de hechos
    int Insertadas,
    int Eliminadas,             // solo si se pidió limpiar la tabla antes de cargar
    TimeSpan Duracion,
    string? Error = null)
{
    public bool Exitoso => Error is null;
}
