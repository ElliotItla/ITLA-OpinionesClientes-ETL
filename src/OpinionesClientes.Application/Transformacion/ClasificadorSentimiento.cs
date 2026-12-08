using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace OpinionesClientes.Application.Transformacion;

/// <summary>
/// Reglas para obtener la clasificación y el puntaje de las fuentes que no los traen
/// (las mismas de la Entrega 2):
/// - Reseñas web: se clasifican por el rating (4-5 Positiva, 3 Neutra, 1-2 Negativa).
/// - Comentarios sociales: se clasifican contando palabras positivas y negativas del texto,
///   y como no traen puntaje, se les asigna uno estimado según esa clasificación.
/// </summary>
public static class ClasificadorSentimiento
{
    private static readonly HashSet<string> PalabrasPositivas = new()
    {
        "excelente", "bueno", "buena", "buenisimo", "encanta", "encanto", "recomiendo", "recomendado",
        "perfecto", "perfecta", "genial", "satisfecho", "satisfecha", "rapido", "rapida", "feliz",
        "mejor", "increible", "calidad", "gracias", "maravilloso", "util", "comodo", "facil"
    };

    private static readonly HashSet<string> PalabrasNegativas = new()
    {
        "malo", "mala", "pesimo", "pesima", "terrible", "horrible", "decepcion", "decepcionado",
        "decepcionada", "lento", "lenta", "defectuoso", "defectuosa", "roto", "rota", "peor",
        "problema", "problemas", "queja", "nunca", "devolver", "devolucion", "caro", "falla", "fallo"
    };

    private static readonly Regex NoLetras = new("[^a-z]+", RegexOptions.Compiled);

    /// <summary>Rating o puntaje de 1 a 5 → clasificación.</summary>
    public static string PorPuntaje(int puntaje) =>
        puntaje >= 4 ? "Positiva" : puntaje == 3 ? "Neutra" : "Negativa";

    /// <summary>Cuenta palabras positivas y negativas; gana la que más aparezca.</summary>
    public static string PorTexto(string comentario)
    {
        var palabras = NoLetras.Split(SinAcentos(comentario).ToLowerInvariant());
        int positivas = palabras.Count(PalabrasPositivas.Contains);
        int negativas = palabras.Count(PalabrasNegativas.Contains);
        return positivas > negativas ? "Positiva" : negativas > positivas ? "Negativa" : "Neutra";
    }

    /// <summary>
    /// Puntaje estimado para comentarios sociales (no traen puntaje y la columna es obligatoria).
    /// Se usa el valor central del rango de cada clasificación: Positiva 4, Neutra 3, Negativa 2.
    /// </summary>
    public static byte PuntajeEstimado(string clasificacion) => clasificacion switch
    {
        "Positiva" => 4,
        "Negativa" => 2,
        _ => 3
    };

    private static string SinAcentos(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
