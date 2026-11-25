namespace OpinionesClientes.Domain.Dimensiones;

// Filas de las dimensiones del DataWarehouse (OpinionesClientesDW), sin la clave
// sustituta (…Key), que la genera SQL Server con IDENTITY.

public record DimCliente(
    string IdClienteOrigen,
    string Nombre,
    string? Email,
    string? Pais,
    string? RangoEdad,
    string? TipoCliente);

public record DimProducto(
    string IdProductoOrigen,
    string Nombre,
    string Categoria);

public record DimFecha(
    int FechaKey,          // AAAAMMDD, por ejemplo 20250715
    DateTime Fecha,
    byte Dia,
    byte Mes,
    string NombreMes,
    byte Trimestre,
    short Anio);

public record DimFuente(
    string TipoFuente,     // Encuesta Interna, Reseña Web, Red Social
    string Plataforma);    // EncuestaInterna, Web, Facebook, Instagram, Twitter

public record DimSentimiento(string Clasificacion);

/// <summary>Valores usados cuando una opinión no trae cliente o producto (miembro "desconocido").</summary>
public static class MiembroDesconocido
{
    public const string Id = "N/D";
    public const string Nombre = "Desconocido";
}
