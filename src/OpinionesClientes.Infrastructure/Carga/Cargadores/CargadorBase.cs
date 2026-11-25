using System.Data;
using System.Diagnostics;
using OpinionesClientes.Application.Interfaces;
using OpinionesClientes.Domain.Entidades;

namespace OpinionesClientes.Infrastructure.Carga.Cargadores;

/// <summary>
/// Pasos comunes a todas las dimensiones: preparar filas, guardarlas y medir el tiempo.
/// Cada dimensión solo define de dónde lee y cómo transforma (método PrepararAsync).
/// </summary>
public abstract class CargadorBase : ICargadorDimension
{
    private readonly EscritorDimension _escritor;

    protected CargadorBase(EscritorDimension escritor) => _escritor = escritor;

    public abstract string Dimension { get; }
    protected abstract string Tabla { get; }
    protected abstract string[] Claves { get; }
    protected abstract string[] Atributos { get; }
    /// <summary>true = actualiza los atributos que cambiaron (SCD tipo 1); false = solo inserta lo nuevo.</summary>
    protected virtual bool ActualizarExistentes => true;

    /// <summary>Lee las fuentes y devuelve las filas ya transformadas, en un DataTable.</summary>
    protected abstract Task<DataTable> PrepararAsync(CancellationToken c);

    public async Task<ResultadoCarga> CargarAsync(CancellationToken c)
    {
        var cronometro = Stopwatch.StartNew();
        var datos = await PrepararAsync(c);
        var (insertadas, actualizadas) = await _escritor.GuardarAsync(Tabla, Claves, Atributos, datos, ActualizarExistentes, c);
        return new ResultadoCarga(Dimension, datos.Rows.Count, insertadas, actualizadas, cronometro.Elapsed);
    }

    /// <summary>Corta el texto al tamaño de la columna para que SQL Server no lo rechace.</summary>
    protected static string? Recortar(string? s, int maximo) => s is null || s.Length <= maximo ? s : s[..maximo];

    protected static DataTable CrearTabla(params (string Nombre, Type Tipo)[] columnas)
    {
        var tabla = new DataTable();
        foreach (var (nombre, tipo) in columnas) tabla.Columns.Add(nombre, tipo);
        return tabla;
    }

    protected static object Valor(object? v) => v ?? DBNull.Value;
}
