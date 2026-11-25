using System.Data;
using Microsoft.Extensions.Logging;
using OpinionesClientes.Application.Transformacion;

namespace OpinionesClientes.Infrastructure.Carga.Cargadores;

/// <summary>
/// Dim_Sentimiento: catálogo de clasificaciones (Positiva, Neutra, Negativa).
/// Siempre se cargan las tres, aunque una no aparezca en los datos, porque las reseñas
/// y los comentarios sociales se clasificarán en la carga de la tabla de hechos.
/// </summary>
public class CargadorDimSentimiento : CargadorBase
{
    private static readonly string[] Base = { "Positiva", "Neutra", "Negativa" };
    private readonly LectorStaging _staging;
    private readonly ILogger<CargadorDimSentimiento> _logger;

    public CargadorDimSentimiento(LectorStaging staging, EscritorDimension escritor, ILogger<CargadorDimSentimiento> logger)
        : base(escritor) { _staging = staging; _logger = logger; }

    public override string Dimension => "Dim_Sentimiento";
    protected override string Tabla => "dbo.Dim_Sentimiento";
    protected override string[] Claves => new[] { "Clasificacion" };
    protected override string[] Atributos => Array.Empty<string>();

    protected override async Task<DataTable> PrepararAsync(CancellationToken c)
    {
        var valores = new HashSet<string>(Base);
        var noReconocidos = 0;
        foreach (var crudo in await _staging.ClasificacionesAsync(c))
        {
            var v = Normalizador.NormalizarClasificacion(crudo);
            if (v is null) noReconocidos++;
            else valores.Add(v);
        }

        _logger.LogInformation("Dim_Sentimiento: {Total} clasificaciones; {NoReconocidos} valores no reconocidos", valores.Count, noReconocidos);

        var tabla = CrearTabla(("Clasificacion", typeof(string)));
        foreach (var v in valores) tabla.Rows.Add(v);
        return tabla;
    }
}
