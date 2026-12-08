using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OpinionesClientes.Application.Transformacion;
using OpinionesClientes.Infrastructure.Configuracion;

namespace OpinionesClientes.Infrastructure.Carga;

/// <summary>
/// Lee de las 5 dimensiones ya cargadas la relación "valor de origen → clave sustituta".
/// Se hace una sola consulta por dimensión y luego las búsquedas son en memoria.
/// </summary>
public class LectorDimensiones
{
    private readonly string _cadenaConexion;

    public LectorDimensiones(IOptions<OpcionesCarga> opciones, IConfiguration configuracion)
    {
        var nombre = opciones.Value.NombreConexion;
        _cadenaConexion = configuracion.GetConnectionString(nombre)
            ?? throw new InvalidOperationException($"Falta la cadena de conexión '{nombre}'.");
    }

    public async Task<ClavesDimensiones> LeerAsync(CancellationToken c)
    {
        var claves = new ClavesDimensiones();
        await using var conexion = new SqlConnection(_cadenaConexion);
        await conexion.OpenAsync(c);

        await LeerAsync(conexion, "SELECT IdClienteOrigen, ClienteKey FROM dbo.Dim_Cliente",
            r => claves.Clientes[r.GetString(0)] = r.GetInt32(1), c);
        await LeerAsync(conexion, "SELECT IdProductoOrigen, ProductoKey FROM dbo.Dim_Producto",
            r => claves.Productos[r.GetString(0)] = r.GetInt32(1), c);
        await LeerAsync(conexion, "SELECT Fecha, FechaKey FROM dbo.Dim_Fecha",
            r => claves.Fechas[r.GetDateTime(0).Date] = r.GetInt32(1), c);
        await LeerAsync(conexion, "SELECT TipoFuente, Plataforma, FuenteKey FROM dbo.Dim_Fuente",
            r => claves.Fuentes[(r.GetString(0), r.GetString(1))] = r.GetInt32(2), c);
        await LeerAsync(conexion, "SELECT Clasificacion, SentimientoKey FROM dbo.Dim_Sentimiento",
            r => claves.Sentimientos[r.GetString(0)] = r.GetInt32(1), c);

        return claves;
    }

    private static async Task LeerAsync(SqlConnection conexion, string consulta, Action<SqlDataReader> agregar, CancellationToken c)
    {
        await using var comando = new SqlCommand(consulta, conexion);
        await using var lector = await comando.ExecuteReaderAsync(c);
        while (await lector.ReadAsync(c))
            agregar(lector);
    }
}
