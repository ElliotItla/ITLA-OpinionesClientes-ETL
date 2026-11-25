using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace OpinionesClientes.Application.Transformacion;

/// <summary>
/// Reglas de limpieza y conversión (TRANSFORMACIÓN), reutilizadas de la Entrega 2.
/// Son funciones puras: reciben un valor y devuelven el valor limpio, sin tocar bases de datos.
/// </summary>
public static class Normalizador
{
    private static readonly CultureInfo Espanol = CultureInfo.GetCultureInfo("es-ES");
    private static readonly Regex Espacios = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex Email = new(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.Compiled);
    private static readonly Regex IdConPrefijo = new(@"^[A-Za-z]*0*(\d+)$", RegexOptions.Compiled);
    private static readonly HashSet<string> ValoresNulos =
        new(StringComparer.OrdinalIgnoreCase) { "null", "n/a", "na", "-", "none", "nan" };

    private static readonly string[] FormatosFecha =
    {
        "yyyy-MM-dd", "yyyy/MM/dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss",
        "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "MM/dd/yyyy", "M/d/yyyy"
    };

    private static readonly string[] Meses =
    {
        "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
        "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"
    };

    /// <summary>Quita espacios sobrantes; devuelve null si está vacío o es "null", "N/A", etc.</summary>
    public static string? Limpiar(string? valor)
    {
        if (valor is null) return null;
        var t = Espacios.Replace(valor.Trim(), " ");
        return t.Length == 0 || ValoresNulos.Contains(t) ? null : t;
    }

    /// <summary>
    /// Unifica los ids de clientes y productos: las fuentes usan "7", "C007" o "P007"
    /// para el mismo dato. Se quita la letra y los ceros a la izquierda: "C007" → "7".
    /// </summary>
    public static string? NormalizarId(string? valor)
    {
        var t = Limpiar(valor);
        if (t is null) return null;
        var m = IdConPrefijo.Match(t);
        return m.Success ? m.Groups[1].Value : t.ToUpperInvariant();
    }

    /// <summary>"jUAN pérez" → "Juan Pérez".</summary>
    public static string ATitulo(string s) => Espanol.TextInfo.ToTitleCase(s.ToLower(Espanol));

    /// <summary>Correo en minúscula; null si no tiene formato válido.</summary>
    public static string? NormalizarEmail(string? valor)
    {
        var t = Limpiar(valor)?.ToLowerInvariant();
        return t is not null && Email.IsMatch(t) ? t : null;
    }

    public static bool TryParseFecha(string? valor, out DateTime fecha)
    {
        fecha = default;
        var t = Limpiar(valor);
        if (t is null) return false;
        if (!DateTime.TryParseExact(t, FormatosFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
            return false;
        fecha = fecha.Date;
        return true;
    }

    public static string NombreMes(int mes) => Meses[mes - 1];

    /// <summary>Unifica variantes: "positivo", "Positive", "neutral" → "Positiva" / "Neutra" / "Negativa"
    /// (los mismos valores que ya tiene Dim_Sentimiento).</summary>
    public static string? NormalizarClasificacion(string? valor)
    {
        var t = Limpiar(valor);
        if (t is null) return null;
        return SinAcentos(t).ToLowerInvariant() switch
        {
            "positiva" or "positivo" or "positive" => "Positiva",
            "negativa" or "negativo" or "negative" => "Negativa",
            "neutral" or "neutra" or "neutro"      => "Neutra",
            _ => null
        };
    }

    /// <summary>
    /// Convierte el tipo y el canal técnicos de staging en los valores que usa Dim_Fuente
    /// (Encuesta/CSV, Reseña web/Sitio web, Red social/Facebook, Instagram o X).
    /// </summary>
    public static (string TipoFuente, string Plataforma) NormalizarFuente(string tipoStaging, string? canal)
    {
        var plataforma = Limpiar(canal);
        return tipoStaging switch
        {
            "Csv"       => ("Encuesta", "CSV"),
            "BaseDatos" => ("Reseña web", "Sitio web"),
            "Api"       => ("Red social", plataforma is null ? "Desconocida"
                                          : plataforma.Equals("Twitter", StringComparison.OrdinalIgnoreCase) ? "X"
                                          : ATitulo(plataforma)),
            _           => (tipoStaging, plataforma ?? "Desconocida")
        };
    }

    private static string SinAcentos(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
