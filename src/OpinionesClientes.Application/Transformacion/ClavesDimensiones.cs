namespace OpinionesClientes.Application.Transformacion;

/// <summary>
/// Diccionarios "valor de origen → clave sustituta" leídos de las dimensiones ya cargadas.
/// Con ellos cada opinión de staging se traduce a las claves (…Key) de Fact_Opinion.
/// </summary>
public class ClavesDimensiones
{
    public Dictionary<string, int> Clientes { get; } = new(StringComparer.OrdinalIgnoreCase);    // IdClienteOrigen → ClienteKey
    public Dictionary<string, int> Productos { get; } = new(StringComparer.OrdinalIgnoreCase);   // IdProductoOrigen → ProductoKey
    public Dictionary<DateTime, int> Fechas { get; } = new();                                     // Fecha → FechaKey
    public Dictionary<(string Tipo, string Plataforma), int> Fuentes { get; } = new();            // (TipoFuente, Plataforma) → FuenteKey
    public Dictionary<string, int> Sentimientos { get; } = new(StringComparer.OrdinalIgnoreCase); // Clasificacion → SentimientoKey
}
