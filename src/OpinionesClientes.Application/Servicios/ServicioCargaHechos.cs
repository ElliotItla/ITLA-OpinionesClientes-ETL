using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OpinionesClientes.Application.Interfaces;
using OpinionesClientes.Domain.Entidades;

namespace OpinionesClientes.Application.Servicios;

/// <summary>
/// Orquesta la CARGA DE HECHOS del DataWarehouse. Se ejecuta después de las dimensiones.
/// Hoy el modelo tiene una sola tabla de hechos (Fact_Opinion); si se agregan más,
/// basta con registrar otro ICargadorHechos.
/// </summary>
public class ServicioCargaHechos
{
    private readonly IEnumerable<ICargadorHechos> _cargadores;
    private readonly ILogger<ServicioCargaHechos> _logger;

    public ServicioCargaHechos(IEnumerable<ICargadorHechos> cargadores, ILogger<ServicioCargaHechos> logger)
    {
        _cargadores = cargadores;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ResultadoCargaHechos>> EjecutarAsync(CancellationToken cancelacion)
    {
        var cronometro = Stopwatch.StartNew();
        _logger.LogInformation("=== Inicio de carga de hechos ===");

        var resultados = new List<ResultadoCargaHechos>();
        foreach (var cargador in _cargadores)
        {
            var r = await CargarAsync(cargador, cancelacion);
            resultados.Add(r);

            if (r.Exitoso)
                _logger.LogInformation(
                    "{Tabla}: {Staging} filas en staging | {Duplicadas} duplicadas | {Rechazadas} rechazadas | {YaCargadas} ya cargadas | {Insertadas} insertadas | {Ms} ms",
                    r.Tabla, r.FilasStaging, r.DuplicadasStaging, r.Rechazadas, r.YaCargadas, r.Insertadas, (long)r.Duracion.TotalMilliseconds);
            else
                _logger.LogWarning("{Tabla}: FALLÓ ({Error})", r.Tabla, r.Error);
        }

        _logger.LogInformation("=== Fin de carga de hechos: {Ok}/{Total} correctas en {Ms} ms ===",
            resultados.Count(r => r.Exitoso), resultados.Count, cronometro.ElapsedMilliseconds);
        return resultados;
    }

    private async Task<ResultadoCargaHechos> CargarAsync(ICargadorHechos cargador, CancellationToken cancelacion)
    {
        var cronometro = Stopwatch.StartNew();
        try
        {
            _logger.LogInformation("Cargando {Tabla}...", cargador.Tabla);
            return await cargador.CargarAsync(cancelacion);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al cargar {Tabla}", cargador.Tabla);
            return new ResultadoCargaHechos(cargador.Tabla, 0, 0, 0, 0, 0, 0, cronometro.Elapsed, ex.Message);
        }
    }
}
