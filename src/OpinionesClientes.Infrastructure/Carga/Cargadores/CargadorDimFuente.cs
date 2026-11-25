using System.Data;
using Microsoft.Extensions.Logging;
using OpinionesClientes.Application.Transformacion;

namespace OpinionesClientes.Infrastructure.Carga.Cargadores;

/// <summary>
/// Dim_Fuente: de dónde vino cada opinión. Combina el tipo de fuente (Encuesta, Reseña web,
/// Red social) con la plataforma (CSV, Sitio web, Facebook, Instagram, X), usando los mismos
/// valores que ya existían en la dimensión para no duplicar filas.
/// </summary>
public class CargadorDimFuente : CargadorBase
{
    private readonly LectorStaging _staging;
    private readonly ILogger<CargadorDimFuente> _logger;

    public CargadorDimFuente(LectorStaging staging, EscritorDimension escritor, ILogger<CargadorDimFuente> logger)
        : base(escritor) { _staging = staging; _logger = logger; }

    public override string Dimension => "Dim_Fuente";
    protected override string Tabla => "dbo.Dim_Fuente";
    protected override string[] Claves => new[] { "TipoFuente", "Plataforma" };
    protected override string[] Atributos => Array.Empty<string>();

    protected override async Task<DataTable> PrepararAsync(CancellationToken c)
    {
        var fuentes = new HashSet<(string, string)>();
        foreach (var (tipo, canal) in await _staging.FuentesAsync(c))
        {
            fuentes.Add(Normalizador.NormalizarFuente(tipo, canal));
        }

        _logger.LogInformation("Dim_Fuente: {Total} combinaciones tipo/plataforma", fuentes.Count);

        var tabla = CrearTabla(("TipoFuente", typeof(string)), ("Plataforma", typeof(string)));
        foreach (var (tipo, plataforma) in fuentes.OrderBy(f => f.Item1).ThenBy(f => f.Item2))
            tabla.Rows.Add(Recortar(tipo, 30), Recortar(plataforma, 50));
        return tabla;
    }
}
