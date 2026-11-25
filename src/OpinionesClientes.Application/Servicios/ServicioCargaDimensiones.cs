using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OpinionesClientes.Application.Interfaces;
using OpinionesClientes.Domain.Entidades;

namespace OpinionesClientes.Application.Servicios;

/// <summary>
/// Orquesta la CARGA DE DIMENSIONES del DataWarehouse.
/// Las 5 dimensiones no dependen entre sí, así que se cargan en paralelo (Task.WhenAll).
/// Si una falla, se registra el error y las demás continúan.
/// </summary>
public class ServicioCargaDimensiones
{
    private readonly IEnumerable<ICargadorDimension> _cargadores;
    private readonly ILogger<ServicioCargaDimensiones> _logger;

    public ServicioCargaDimensiones(IEnumerable<ICargadorDimension> cargadores, ILogger<ServicioCargaDimensiones> logger)
    {
        _cargadores = cargadores;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ResultadoCarga>> EjecutarAsync(CancellationToken cancelacion)
    {
        var cronometro = Stopwatch.StartNew();
        _logger.LogInformation("=== Inicio de carga de dimensiones ===");

        var resultados = await Task.WhenAll(_cargadores.Select(c => CargarAsync(c, cancelacion)));

        foreach (var r in resultados)
        {
            if (r.Exitoso)
                _logger.LogInformation("{Dimension}: {Leidas} filas | {Insertadas} insertadas | {Actualizadas} actualizadas | {SinCambios} sin cambios | {Ms} ms",
                    r.Dimension, r.Leidas, r.Insertadas, r.Actualizadas, r.SinCambios, (long)r.Duracion.TotalMilliseconds);
            else
                _logger.LogWarning("{Dimension}: FALLÓ ({Error})", r.Dimension, r.Error);
        }

        _logger.LogInformation("=== Fin de carga de dimensiones: {Ok}/{Total} correctas en {Ms} ms ===",
            resultados.Count(r => r.Exitoso), resultados.Length, cronometro.ElapsedMilliseconds);
        return resultados;
    }

    private async Task<ResultadoCarga> CargarAsync(ICargadorDimension cargador, CancellationToken cancelacion)
    {
        var cronometro = Stopwatch.StartNew();
        try
        {
            _logger.LogInformation("Cargando {Dimension}...", cargador.Dimension);
            return await cargador.CargarAsync(cancelacion);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al cargar {Dimension}", cargador.Dimension);
            return new ResultadoCarga(cargador.Dimension, 0, 0, 0, cronometro.Elapsed, ex.Message);
        }
    }
}
