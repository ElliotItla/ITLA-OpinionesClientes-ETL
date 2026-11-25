using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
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
