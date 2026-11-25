using System.Data;
using Microsoft.Extensions.Logging;
using OpinionesClientes.Application.Transformacion;
using OpinionesClientes.Domain.Dimensiones;

namespace OpinionesClientes.Infrastructure.Carga.Cargadores;

/// <summary>
/// Dim_Fecha: genera un calendario continuo, día por día, desde la fecha más antigua
/// hasta la más reciente de las opiniones. Así no quedan "huecos" en los reportes por fecha.
/// FechaKey tiene formato AAAAMMDD (20250715), fácil de leer y de ordenar.
/// Las fechas se comparan por la columna Fecha y las que ya existen no se modifican:
/// solo se agregan los días que falten.
/// </summary>
public class CargadorDimFecha : CargadorBase
{
    private readonly LectorStaging _staging;
    private readonly ILogger<CargadorDimFecha> _logger;

    public CargadorDimFecha(LectorStaging staging, EscritorDimension escritor, ILogger<CargadorDimFecha> logger)
        : base(escritor) { _staging = staging; _logger = logger; }

    public override string Dimension => "Dim_Fecha";
    protected override string Tabla => "dbo.Dim_Fecha";
    protected override string[] Claves => new[] { "Fecha" };
    protected override string[] Atributos => new[] { "FechaKey", "Dia", "Mes", "NombreMes", "Trimestre", "Anio" };
    protected override bool ActualizarExistentes => false;

    protected override async Task<DataTable> PrepararAsync(CancellationToken c)
    {
        var validas = new List<DateTime>();
        var invalidas = 0;
        foreach (var valor in await _staging.FechasAsync(c))
        {
            if (Normalizador.TryParseFecha(valor, out var f)) validas.Add(f);
            else invalidas++;
        }

        var tabla = CrearTabla(("FechaKey", typeof(int)), ("Fecha", typeof(DateTime)), ("Dia", typeof(byte)),
                               ("Mes", typeof(byte)), ("NombreMes", typeof(string)), ("Trimestre", typeof(byte)), ("Anio", typeof(short)));
        if (validas.Count == 0)
        {
            _logger.LogWarning("Dim_Fecha: staging no tiene fechas válidas");
            return tabla;
        }

        var desde = validas.Min();
        var hasta = validas.Max();
        for (var d = desde; d <= hasta; d = d.AddDays(1))
        {
            var fila = new DimFecha(d.Year * 10000 + d.Month * 100 + d.Day, d, (byte)d.Day, (byte)d.Month,
                                    Normalizador.NombreMes(d.Month), (byte)((d.Month - 1) / 3 + 1), (short)d.Year);
            tabla.Rows.Add(fila.FechaKey, fila.Fecha, fila.Dia, fila.Mes, fila.NombreMes, fila.Trimestre, fila.Anio);
        }

        _logger.LogInformation("Dim_Fecha: calendario del {Desde:yyyy-MM-dd} al {Hasta:yyyy-MM-dd} ({Dias} días); {Invalidas} fechas inválidas ignoradas",
            desde, hasta, tabla.Rows.Count, invalidas);
        return tabla;
    }
}
