using System.Data;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpinionesClientes.Application.Interfaces;
using OpinionesClientes.Application.Transformacion;
using OpinionesClientes.Domain.Entidades;
using OpinionesClientes.Domain.Hechos;
using OpinionesClientes.Infrastructure.Configuracion;

namespace OpinionesClientes.Infrastructure.Carga.Cargadores;

/// <summary>
/// Fact_Opinion: una fila por cada opinión (encuesta, reseña web o comentario social).
/// Antes de insertar se filtra para cargar SOLO LO NECESARIO:
///   1) de staging se toma una sola versión de cada opinión (sin duplicados entre ejecuciones),
///   2) se rechazan las que no pasan las validaciones (fecha, puntaje, texto, etc.),
///   3) se omiten las que ya están en Fact_Opinion (carga incremental).
/// </summary>
public class CargadorFactOpinion : ICargadorHechos
{
    private readonly LectorStaging _staging;
    private readonly LectorDimensiones _dimensiones;
    private readonly EscritorHechos _escritor;
    private readonly OpcionesCarga _opciones;
    private readonly ILogger<CargadorFactOpinion> _logger;

    public CargadorFactOpinion(LectorStaging staging, LectorDimensiones dimensiones, EscritorHechos escritor,
                               IOptions<OpcionesCarga> opciones, ILogger<CargadorFactOpinion> logger)
    {
        _staging = staging;
        _dimensiones = dimensiones;
        _escritor = escritor;
        _opciones = opciones.Value;
        _logger = logger;
    }

    public string Tabla => "Fact_Opinion";

    public async Task<ResultadoCargaHechos> CargarAsync(CancellationToken c)
    {
        var cronometro = Stopwatch.StartNew();

        // 0) Recarga completa (opcional): vaciar la tabla de hechos
        var eliminadas = 0;
        if (_opciones.LimpiarHechosAntesDeCargar)
        {
            eliminadas = await _escritor.LimpiarAsync(c);
            _logger.LogInformation("Fact_Opinion: recarga completa, {Eliminadas} filas eliminadas", eliminadas);
        }

        // 1) Lectura: opiniones de staging (una versión por opinión), claves de dimensiones y lo ya cargado
        var (opiniones, filasStaging) = await _staging.OpinionesAsync(c);
        var claves = await _dimensiones.LeerAsync(c);
        var cargadas = await _escritor.ClavesCargadasAsync(c);
        var duplicadasStaging = filasStaging - opiniones.Count;

        // 2) Transformación y filtros
        var transformador = new TransformadorOpinion(claves);
        var motivos = new Dictionary<string, int>();
        var nuevas = new List<HechoOpinion>();
        var enEsteLote = new HashSet<(int, string)>();
        int rechazadas = 0, yaCargadas = 0;

        foreach (var opinion in opiniones)
        {
            c.ThrowIfCancellationRequested();

            if (!transformador.TryTransformar(opinion, out var hecho, out var motivo))
            {
                rechazadas++;
                motivos[motivo!] = motivos.GetValueOrDefault(motivo!) + 1;
                _logger.LogDebug("Rechazada {Fuente} {Id}: {Motivo}", opinion.TipoFuente, opinion.IdOrigen, motivo);
                continue;
            }

            var clave = (hecho!.FuenteKey, hecho.IdOpinionOrigen);
            if (cargadas.Contains(clave) || !enEsteLote.Add(clave))
            {
                yaCargadas++;
                continue;
            }
            nuevas.Add(hecho);
        }

        foreach (var (motivo, cantidad) in motivos.OrderByDescending(m => m.Value))
            _logger.LogWarning("Fact_Opinion: {Cantidad} rechazadas por \"{Motivo}\"", cantidad, motivo);

        _logger.LogInformation(
            "Fact_Opinion: {Nuevas} opiniones nuevas para cargar ({ClienteNd} con cliente Desconocido, {ProductoNd} con producto Desconocido)",
            nuevas.Count, transformador.ConClienteDesconocido, transformador.ConProductoDesconocido);

        // 3) Carga
        var insertadas = await _escritor.InsertarAsync(ATabla(nuevas), c);

        return new ResultadoCargaHechos(Tabla, filasStaging, duplicadasStaging, rechazadas, yaCargadas,
                                        insertadas, eliminadas, cronometro.Elapsed);
    }

    private static DataTable ATabla(IEnumerable<HechoOpinion> hechos)
    {
        var tabla = new DataTable();
        tabla.Columns.Add("FechaKey", typeof(int));
        tabla.Columns.Add("ClienteKey", typeof(int));
        tabla.Columns.Add("ProductoKey", typeof(int));
        tabla.Columns.Add("FuenteKey", typeof(int));
        tabla.Columns.Add("SentimientoKey", typeof(int));
        tabla.Columns.Add("IdOpinionOrigen", typeof(string));
        tabla.Columns.Add("Comentario", typeof(string));
        tabla.Columns.Add("PuntajeSatisfaccion", typeof(byte));
        tabla.Columns.Add("Rating", typeof(byte));

        foreach (var h in hechos)
            tabla.Rows.Add(h.FechaKey, h.ClienteKey, h.ProductoKey, h.FuenteKey, h.SentimientoKey, h.IdOpinionOrigen,
                           (object?)h.Comentario ?? DBNull.Value, h.PuntajeSatisfaccion, (object?)h.Rating ?? DBNull.Value);
        return tabla;
    }
}
