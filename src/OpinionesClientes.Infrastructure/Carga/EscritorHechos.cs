using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OpinionesClientes.Infrastructure.Configuracion;

namespace OpinionesClientes.Infrastructure.Carga;

/// <summary>
/// Escribe en dbo.Fact_Opinion. La opinión se identifica por su fuente (FuenteKey)
/// y su id de origen (IdOpinionOrigen): con eso se sabe si ya fue cargada.
/// </summary>
public class EscritorHechos
{
    private const string Tabla = "dbo.Fact_Opinion";
    private static readonly string[] Columnas =
    {
        "FechaKey", "ClienteKey", "ProductoKey", "FuenteKey", "SentimientoKey",
        "IdOpinionOrigen", "Comentario", "PuntajeSatisfaccion", "Rating"
    };

    private readonly string _cadenaConexion;

    public EscritorHechos(IOptions<OpcionesCarga> opciones, IConfiguration configuracion)
    {
        var nombre = opciones.Value.NombreConexion;
        _cadenaConexion = configuracion.GetConnectionString(nombre)
            ?? throw new InvalidOperationException($"Falta la cadena de conexión '{nombre}'.");
    }

    /// <summary>Opiniones que ya están en la tabla de hechos, para no volver a cargarlas.</summary>
    public async Task<HashSet<(int FuenteKey, string IdOpinionOrigen)>> ClavesCargadasAsync(CancellationToken c)
    {
        var cargadas = new HashSet<(int, string)>();
        await using var conexion = new SqlConnection(_cadenaConexion);
        await conexion.OpenAsync(c);
        await using var comando = new SqlCommand($"SELECT FuenteKey, IdOpinionOrigen FROM {Tabla}", conexion);
        await using var lector = await comando.ExecuteReaderAsync(c);
        while (await lector.ReadAsync(c))
            cargadas.Add((lector.GetInt32(0), lector.GetString(1)));
        return cargadas;
    }

    /// <summary>Recarga completa: vacía la tabla de hechos y reinicia su contador IDENTITY.</summary>
    public async Task<int> LimpiarAsync(CancellationToken c)
    {
        await using var conexion = new SqlConnection(_cadenaConexion);
        await conexion.OpenAsync(c);
        await using var comando = new SqlCommand(
            $"DELETE FROM {Tabla}; DECLARE @n INT = @@ROWCOUNT; DBCC CHECKIDENT ('{Tabla}', RESEED, 0) WITH NO_INFOMSGS; SELECT @n;", conexion);
        return Convert.ToInt32(await comando.ExecuteScalarAsync(c));
    }

    /// <summary>
    /// Inserta las filas nuevas en una sola transacción:
    /// 1) tabla temporal #Hechos con las mismas columnas, 2) copia masiva con SqlBulkCopy,
    /// 3) INSERT ... SELECT con NOT EXISTS, como segundo control contra duplicados.
    /// Si algo falla, se deshace todo y la tabla queda como estaba.
    /// </summary>
    public async Task<int> InsertarAsync(DataTable datos, CancellationToken c)
    {
        if (datos.Rows.Count == 0) return 0;
        var lista = string.Join(", ", Columnas.Select(x => $"[{x}]"));

        await using var conexion = new SqlConnection(_cadenaConexion);
        await conexion.OpenAsync(c);
        await using var transaccion = (SqlTransaction)await conexion.BeginTransactionAsync(c);
        try
        {
            await using (var crear = new SqlCommand($"SELECT TOP 0 {lista} INTO #Hechos FROM {Tabla};", conexion, transaccion))
                await crear.ExecuteNonQueryAsync(c);

            using (var copia = new SqlBulkCopy(conexion, SqlBulkCopyOptions.Default, transaccion) { DestinationTableName = "#Hechos" })
            {
                foreach (var col in Columnas) copia.ColumnMappings.Add(col, col);
                await copia.WriteToServerAsync(datos, c);
            }

            var insertar = $@"
                INSERT INTO {Tabla} ({lista})
                SELECT {lista}
                FROM #Hechos AS s
                WHERE NOT EXISTS (SELECT 1 FROM {Tabla} AS f
                                  WHERE f.FuenteKey = s.FuenteKey
                                    AND f.IdOpinionOrigen = s.IdOpinionOrigen);";
            int insertadas;
            await using (var comando = new SqlCommand(insertar, conexion, transaccion))
                insertadas = await comando.ExecuteNonQueryAsync(c);

            await transaccion.CommitAsync(c);
            return insertadas;
        }
        catch
        {
            await transaccion.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
