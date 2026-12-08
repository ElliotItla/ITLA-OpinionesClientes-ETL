using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OpinionesClientes.Domain.Entidades;
using OpinionesClientes.Domain.Enums;
using OpinionesClientes.Infrastructure.Configuracion;

namespace OpinionesClientes.Infrastructure.Carga;

/// <summary>
/// Lee de la tabla stg.Opiniones (llenada en la extracción) los valores
/// distintos que necesita cada dimensión.
/// </summary>
public class LectorStaging
{
    private readonly string _cadenaConexion;

    public LectorStaging(IOptions<OpcionesCarga> opciones, IConfiguration configuracion)
    {
        var nombre = opciones.Value.NombreConexion;
        _cadenaConexion = configuracion.GetConnectionString(nombre)
            ?? throw new InvalidOperationException($"Falta la cadena de conexión '{nombre}'.");
    }

    public Task<List<string?>> ClientesAsync(CancellationToken c) =>
        LeerAsync("SELECT DISTINCT IdCliente FROM stg.Opiniones WHERE IdCliente IS NOT NULL", r => Texto(r, 0), c);

    public Task<List<string?>> ProductosAsync(CancellationToken c) =>
        LeerAsync("SELECT DISTINCT IdProducto FROM stg.Opiniones WHERE IdProducto IS NOT NULL", r => Texto(r, 0), c);

    public Task<List<string?>> FechasAsync(CancellationToken c) =>
        LeerAsync("SELECT DISTINCT Fecha FROM stg.Opiniones WHERE Fecha IS NOT NULL", r => Texto(r, 0), c);

    public Task<List<(string Tipo, string? Canal)>> FuentesAsync(CancellationToken c) =>
        LeerAsync("SELECT DISTINCT TipoFuente, Canal FROM stg.Opiniones", r => (r.GetString(0), Texto(r, 1)), c);

    public Task<List<string?>> ClasificacionesAsync(CancellationToken c) =>
        LeerAsync("SELECT DISTINCT Clasificacion FROM stg.Opiniones WHERE Clasificacion IS NOT NULL", r => Texto(r, 0), c);

    /// <summary>
    /// Opiniones para la tabla de hechos. stg.Opiniones guarda cada ejecución de la extracción
    /// (un IdLote por corrida), así que la misma opinión puede aparecer varias veces.
    /// Se toma solo la versión más reciente de cada opinión (fuente + id de origen) con ROW_NUMBER.
    /// Las filas sin id de origen no se agrupan entre sí: pasan para que la validación las rechace.
    /// </summary>
    public async Task<(List<OpinionCruda> Opiniones, int FilasTotales)> OpinionesAsync(CancellationToken c)
    {
        const string consulta = @"
            WITH Ordenadas AS (
                SELECT TipoFuente, IdOrigen, IdCliente, IdProducto, Fecha, Comentario, Clasificacion, Puntaje, Canal,
                       ROW_NUMBER() OVER (PARTITION BY TipoFuente, ISNULL(IdOrigen, CONCAT('#', IdStaging))
                                          ORDER BY IdStaging DESC) AS Orden
                FROM stg.Opiniones)
            SELECT TipoFuente, IdOrigen, IdCliente, IdProducto, Fecha, Comentario, Clasificacion, Puntaje, Canal
            FROM Ordenadas
            WHERE Orden = 1;";

        var opiniones = await LeerAsync(consulta, r => new OpinionCruda
        {
            TipoFuente = Enum.Parse<TipoFuente>(r.GetString(0)),
            IdOrigen = Texto(r, 1),
            IdCliente = Texto(r, 2),
            IdProducto = Texto(r, 3),
            Fecha = Texto(r, 4),
            Comentario = Texto(r, 5),
            Clasificacion = Texto(r, 6),
            Puntaje = Texto(r, 7),
            Canal = Texto(r, 8)
        }, c);

        var total = (await LeerAsync("SELECT COUNT(*) FROM stg.Opiniones", r => r.GetInt32(0), c))[0];
        return (opiniones, total);
    }

    private async Task<List<T>> LeerAsync<T>(string consulta, Func<SqlDataReader, T> mapear, CancellationToken c)
    {
        var lista = new List<T>();
        await using var conexion = new SqlConnection(_cadenaConexion);
        await conexion.OpenAsync(c);
        await using var comando = new SqlCommand(consulta, conexion);
        await using var lector = await comando.ExecuteReaderAsync(c);
        while (await lector.ReadAsync(c))
            lista.Add(mapear(lector));
        return lista;
    }

    private static string? Texto(SqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);
}
