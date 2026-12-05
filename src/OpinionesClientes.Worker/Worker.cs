using Microsoft.Extensions.Options;
using OpinionesClientes.Application.Servicios;

namespace OpinionesClientes.Worker;

public class OpcionesWorker
{
    /// <summary>Cada cuántos minutos repetir el proceso. 0 = ejecutar una sola vez y terminar.</summary>
    public int IntervaloMinutos { get; set; } = 0;
    public string CarpetaLogs { get; set; } = "logs";
    /// <summary>Etapa E: extraer de CSV, BD y API hacia staging.</summary>
    public bool EjecutarExtraccion { get; set; } = true;
    /// <summary>Etapas T y L de las dimensiones: transformar y cargar en el DataWarehouse.</summary>
    public bool EjecutarCargaDimensiones { get; set; } = true;
    /// <summary>Etapas T y L de los hechos: cargar Fact_Opinion (necesita las dimensiones ya cargadas).</summary>
    public bool EjecutarCargaHechos { get; set; } = true;
}

/// <summary>
/// Servicio en segundo plano que ejecuta el proceso ETL:
/// 1) extracción hacia staging, 2) carga de las dimensiones, 3) carga de los hechos del DataWarehouse.
/// Cada etapa se puede activar o desactivar en appsettings.json.
/// </summary>
public class Worker : BackgroundService
{
    private readonly ServicioExtraccion _extraccion;
    private readonly ServicioCargaDimensiones _dimensiones;
    private readonly ServicioCargaHechos _hechos;
    private readonly OpcionesWorker _opciones;
    private readonly IHostApplicationLifetime _ciclo;
    private readonly ILogger<Worker> _logger;

    public Worker(ServicioExtraccion extraccion, ServicioCargaDimensiones dimensiones, ServicioCargaHechos hechos, IOptions<OpcionesWorker> opciones,
                  IHostApplicationLifetime ciclo, ILogger<Worker> logger)
    {
        _extraccion = extraccion;
        _dimensiones = dimensiones;
        _hechos = hechos;
        _opciones = opciones.Value;
        _ciclo = ciclo;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        do
        {
            try
            {
                if (_opciones.EjecutarExtraccion)
                    await _extraccion.EjecutarAsync(stoppingToken);

                var dimensionesCorrectas = true;
                if (_opciones.EjecutarCargaDimensiones)
                {
                    var resultados = await _dimensiones.EjecutarAsync(stoppingToken);
                    dimensionesCorrectas = resultados.All(r => r.Exitoso);
                }

                // Los hechos dependen de las dimensiones: si alguna falló, no se cargan
                if (_opciones.EjecutarCargaHechos)
                {
                    if (dimensionesCorrectas)
                        await _hechos.EjecutarAsync(stoppingToken);
                    else
                        _logger.LogWarning("Carga de hechos omitida: una o más dimensiones fallaron");
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "El proceso ETL terminó con un error inesperado");
            }

            if (_opciones.IntervaloMinutos <= 0) break;

            _logger.LogInformation("Próxima ejecución en {Minutos} minutos", _opciones.IntervaloMinutos);
            await Task.Delay(TimeSpan.FromMinutes(_opciones.IntervaloMinutos), stoppingToken);
        }
        while (!stoppingToken.IsCancellationRequested);

        if (_opciones.IntervaloMinutos <= 0)
            _ciclo.StopApplication();   // modo "una sola vez": cerrar al terminar
    }
}
