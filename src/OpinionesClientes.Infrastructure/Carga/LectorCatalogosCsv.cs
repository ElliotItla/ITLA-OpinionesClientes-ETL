using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OpinionesClientes.Infrastructure.Configuracion;

namespace OpinionesClientes.Infrastructure.Carga;

/// <summary>
/// Lee los catálogos maestros del proyecto (clients.csv y products.csv) con CsvHelper.
/// Aportan los datos descriptivos (nombre, correo, categoría) que staging no tiene.
/// </summary>
public class LectorCatalogosCsv
{
    private readonly OpcionesCarga _opciones;
    private readonly string _carpeta;

    public LectorCatalogosCsv(IOptions<OpcionesCarga> opciones, IHostEnvironment entorno)
    {
        _opciones = opciones.Value;
        _carpeta = Path.GetFullPath(Path.Combine(entorno.ContentRootPath, _opciones.CarpetaCsv));
    }

    public Task<List<(string? Id, string? Nombre, string? Email)>> ClientesAsync(CancellationToken c) =>
        LeerAsync(_opciones.ArchivoClientes, csv => (Campo(csv, "IdCliente"), Campo(csv, "Nombre"), Campo(csv, "Email")), c);

    public Task<List<(string? Id, string? Nombre, string? Categoria)>> ProductosAsync(CancellationToken c) =>
        LeerAsync(_opciones.ArchivoProductos, csv => (Campo(csv, "IdProducto"), Campo(csv, "Nombre"), Campo(csv, "Categoría", "Categoria")), c);

    private async Task<List<T>> LeerAsync<T>(string archivo, Func<CsvReader, T> mapear, CancellationToken c)
    {
        var ruta = Path.Combine(_carpeta, archivo);
        if (!File.Exists(ruta))
            throw new FileNotFoundException($"No se encontró el catálogo {ruta}", ruta);

        var config = new CsvConfiguration(CultureInfo.InvariantCulture) { MissingFieldFound = null, BadDataFound = null };
        using var lector = new StreamReader(ruta);
        using var csv = new CsvReader(lector, config);

        await csv.ReadAsync();
        csv.ReadHeader();

        var lista = new List<T>();
        while (await csv.ReadAsync())
        {
            c.ThrowIfCancellationRequested();
            lista.Add(mapear(csv));
        }
        return lista;
    }

    private static string? Campo(CsvReader csv, params string[] nombres)
    {
        foreach (var n in nombres)
            if (csv.TryGetField<string>(n, out var v))
                return v;
        return null;
    }
}
