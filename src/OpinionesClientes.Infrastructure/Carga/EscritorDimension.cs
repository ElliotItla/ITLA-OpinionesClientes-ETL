using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OpinionesClientes.Infrastructure.Configuracion;

namespace OpinionesClientes.Infrastructure.Carga;

/// <summary>
/// Guarda las filas de una dimensión con la técnica "staging temporal + MERGE":
/// 1) crea una tabla temporal con las mismas columnas de la dimensión,
/// 2) copia ahí todas las filas de una vez con SqlBulkCopy,
/// 3) un solo MERGE inserta las filas nuevas y actualiza las que cambiaron (SCD tipo 1).
/// Así la carga se puede repetir sin duplicar datos.
/// </summary>
public class EscritorDimension
{
    private readonly string _cadenaConexion;

    public EscritorDimension(IOptions<OpcionesCarga> opciones, IConfiguration configuracion)
    {
        var nombre = opciones.Value.NombreConexion;
        _cadenaConexion = configuracion.GetConnectionString(nombre)
            ?? throw new InvalidOperationException($"Falta la cadena de conexión '{nombre}'.");
    }

    /// <param name="tabla">Dimensión destino, por ejemplo dbo.Dim_Cliente.</param>
    /// <param name="claves">Columnas que identifican la fila (clave natural).</param>
    /// <param name="atributos">Columnas descriptivas que se actualizan si cambian.</param>
    /// <param name="actualizarExistentes">false = las filas que ya existen no se tocan.</param>
    public async Task<(int Insertadas, int Actualizadas)> GuardarAsync(
        string tabla, string[] claves, string[] atributos, DataTable datos, bool actualizarExistentes, CancellationToken c)
    {
        if (datos.Rows.Count == 0) return (0, 0);

        var columnas = claves.Concat(atributos).ToArray();
        string Lista(string prefijo) => string.Join(", ", columnas.Select(x => $"{prefijo}[{x}]"));

        await using var conexion = new SqlConnection(_cadenaConexion);
        await conexion.OpenAsync(c);

        // 1) Tabla temporal con la misma estructura (tipos y tamaños) que la dimensión
        await using (var crear = new SqlCommand($"SELECT TOP 0 {Lista("")} INTO #Origen FROM {tabla};", conexion))
            await crear.ExecuteNonQueryAsync(c);

        // 2) Copia masiva
        using (var copia = new SqlBulkCopy(conexion) { DestinationTableName = "#Origen" })
        {
            foreach (var col in columnas) copia.ColumnMappings.Add(col, col);
            await copia.WriteToServerAsync(datos, c);
        }

        // 3) MERGE: inserta nuevas y actualiza cambiadas
        var condicion = string.Join(" AND ", claves.Select(k => $"d.[{k}] = s.[{k}]"));
        var actualizar = atributos.Length == 0 || !actualizarExistentes ? "" :
            $@"WHEN MATCHED AND EXISTS (SELECT {string.Join(", ", atributos.Select(a => $"s.[{a}]"))}
                                       EXCEPT
                                       SELECT {string.Join(", ", atributos.Select(a => $"d.[{a}]"))})
                 THEN UPDATE SET {string.Join(", ", atributos.Select(a => $"d.[{a}] = s.[{a}]"))}";

        var merge = $@"
            MERGE {tabla} AS d
            USING #Origen AS s
               ON {condicion}
            {actualizar}
            WHEN NOT MATCHED BY TARGET
                 THEN INSERT ({Lista("")}) VALUES ({Lista("s.")})
            OUTPUT $action;";

        int insertadas = 0, actualizadas = 0;
        await using var comando = new SqlCommand(merge, conexion);
        await using var lector = await comando.ExecuteReaderAsync(c);
        while (await lector.ReadAsync(c))
        {
            if (lector.GetString(0) == "INSERT") insertadas++;
            else actualizadas++;
        }
        return (insertadas, actualizadas);
    }
}
