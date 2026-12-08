using System.Globalization;
using OpinionesClientes.Domain.Dimensiones;
using OpinionesClientes.Domain.Entidades;
using OpinionesClientes.Domain.Enums;
using OpinionesClientes.Domain.Hechos;

namespace OpinionesClientes.Application.Transformacion;

/// <summary>
/// TRANSFORMACIÓN de una opinión de staging en una fila de Fact_Opinion.
/// Valida los datos obligatorios, unifica la clasificación y el puntaje de las 3 fuentes
/// y busca la clave de cada dimensión. Si algo obligatorio falla, devuelve el motivo del rechazo.
/// </summary>
public class TransformadorOpinion
{
    private readonly ClavesDimensiones _claves;
    private readonly int _clienteDesconocido;
    private readonly int _productoDesconocido;

    /// <summary>Opiniones que se cargaron con el cliente o el producto "Desconocido" (N/D).</summary>
    public int ConClienteDesconocido { get; private set; }
    public int ConProductoDesconocido { get; private set; }

    public TransformadorOpinion(ClavesDimensiones claves)
    {
        _claves = claves;
        _clienteDesconocido = claves.Clientes.TryGetValue(MiembroDesconocido.Id, out var c) ? c
            : throw new InvalidOperationException("Dim_Cliente no tiene el miembro Desconocido (N/D). Cargue primero las dimensiones.");
        _productoDesconocido = claves.Productos.TryGetValue(MiembroDesconocido.Id, out var p) ? p
            : throw new InvalidOperationException("Dim_Producto no tiene el miembro Desconocido (N/D). Cargue primero las dimensiones.");
    }

    public bool TryTransformar(OpinionCruda o, out HechoOpinion? hecho, out string? motivoRechazo)
    {
        hecho = null;

        // 1) Identificador de origen: sin él no se puede saber si la opinión ya se cargó
        var idOrigen = Normalizador.Limpiar(o.IdOrigen);
        if (idOrigen is null) return Rechazar("Sin identificador de origen", out motivoRechazo);
        if (idOrigen.Length > 50) idOrigen = idOrigen[..50];

        // 2) Fecha válida y presente en Dim_Fecha
        if (!Normalizador.TryParseFecha(o.Fecha, out var fecha))
            return Rechazar("Fecha vacía o inválida", out motivoRechazo);
        if (!_claves.Fechas.TryGetValue(fecha, out var fechaKey))
            return Rechazar("Fecha fuera del calendario de Dim_Fecha", out motivoRechazo);

        // 3) Fuente
        var (tipoFuente, plataforma) = Normalizador.NormalizarFuente(o.TipoFuente.ToString(), o.Canal);
        if (!_claves.Fuentes.TryGetValue((tipoFuente, plataforma), out var fuenteKey))
            return Rechazar($"Fuente no registrada en Dim_Fuente ({tipoFuente}/{plataforma})", out motivoRechazo);

        // 4) Clasificación, puntaje y rating según la fuente
        var comentario = Normalizador.Limpiar(o.Comentario);
        string clasificacion;
        byte puntaje;
        byte? rating = null;

        switch (o.TipoFuente)
        {
            case TipoFuente.Csv:            // Encuesta: trae clasificación y puntaje de satisfacción
                if (!TryPuntaje(o.Puntaje, out puntaje))
                    return Rechazar("Puntaje de satisfacción vacío o fuera del rango 1-5", out motivoRechazo);
                clasificacion = Normalizador.NormalizarClasificacion(o.Clasificacion)
                                ?? ClasificadorSentimiento.PorPuntaje(puntaje);   // si falta, se deduce del puntaje
                break;

            case TipoFuente.BaseDatos:      // Reseña web: trae rating de 1 a 5
                if (!TryPuntaje(o.Puntaje, out puntaje))
                    return Rechazar("Rating vacío o fuera del rango 1-5", out motivoRechazo);
                rating = puntaje;
                clasificacion = ClasificadorSentimiento.PorPuntaje(puntaje);
                break;

            default:                        // Comentario social: solo trae texto
                if (comentario is null)
                    return Rechazar("Comentario social sin texto (no se puede clasificar)", out motivoRechazo);
                clasificacion = ClasificadorSentimiento.PorTexto(comentario);
                puntaje = ClasificadorSentimiento.PuntajeEstimado(clasificacion);
                break;
        }

        if (!_claves.Sentimientos.TryGetValue(clasificacion, out var sentimientoKey))
            return Rechazar($"Clasificación no registrada en Dim_Sentimiento ({clasificacion})", out motivoRechazo);

        // 5) Cliente y producto: si no vienen o no existen, se usa el miembro Desconocido (N/D)
        var clienteKey = BuscarOMiembroDesconocido(_claves.Clientes, o.IdCliente, _clienteDesconocido, out var clienteNd);
        var productoKey = BuscarOMiembroDesconocido(_claves.Productos, o.IdProducto, _productoDesconocido, out var productoNd);
        if (clienteNd) ConClienteDesconocido++;
        if (productoNd) ConProductoDesconocido++;

        hecho = new HechoOpinion(fechaKey, clienteKey, productoKey, fuenteKey, sentimientoKey,
                                 idOrigen, comentario, puntaje, rating);
        motivoRechazo = null;
        return true;
    }

    private static int BuscarOMiembroDesconocido(Dictionary<string, int> mapa, string? idCrudo, int desconocido, out bool usoDesconocido)
    {
        var id = Normalizador.NormalizarId(idCrudo);
        if (id is not null && mapa.TryGetValue(id, out var clave))
        {
            usoDesconocido = false;
            return clave;
        }
        usoDesconocido = true;
        return desconocido;
    }

    /// <summary>Acepta "4" o "4.0"; debe ser un entero de 1 a 5.</summary>
    private static bool TryPuntaje(string? valor, out byte puntaje)
    {
        puntaje = 0;
        var t = Normalizador.Limpiar(valor);
        if (t is null || !decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out var n)) return false;
        if (n != decimal.Truncate(n) || n < 1 || n > 5) return false;
        puntaje = (byte)n;
        return true;
    }

    private static bool Rechazar(string motivo, out string? motivoRechazo)
    {
        motivoRechazo = motivo;
        return false;
    }
}
