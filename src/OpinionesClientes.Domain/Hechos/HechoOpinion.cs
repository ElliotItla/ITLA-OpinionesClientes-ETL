namespace OpinionesClientes.Domain.Hechos;

/// <summary>
/// Una fila de la tabla de hechos Fact_Opinion: una opinión individual de un cliente
/// sobre un producto, ya con las claves sustitutas (…Key) de cada dimensión.
/// No lleva OpinionKey (IDENTITY) ni EsSatisfecho (columna calculada por SQL Server).
/// </summary>
public record HechoOpinion(
    int FechaKey,
    int ClienteKey,
    int ProductoKey,
    int FuenteKey,
    int SentimientoKey,
    string IdOpinionOrigen,     // id en su fuente: 1, W0001, T0001...
    string? Comentario,
    byte PuntajeSatisfaccion,   // escala común de 1 a 5
    byte? Rating);              // solo reseñas web
