using System.Data;
using Microsoft.Extensions.Logging;
using OpinionesClientes.Application.Transformacion;
using OpinionesClientes.Domain.Dimensiones;

namespace OpinionesClientes.Infrastructure.Carga.Cargadores;

/// <summary>
/// Dim_Producto: une el catálogo maestro (products.csv) con los productos que aparecen en las opiniones.
/// Los productos que no están en el catálogo quedan con categoría "Sin Categoría".
/// </summary>
public class CargadorDimProducto : CargadorBase
{
    private const string SinCategoria = "Sin Categoría";
    private readonly LectorCatalogosCsv _csv;
    private readonly LectorStaging _staging;
    private readonly ILogger<CargadorDimProducto> _logger;

    public CargadorDimProducto(LectorCatalogosCsv csv, LectorStaging staging, EscritorDimension escritor, ILogger<CargadorDimProducto> logger)
        : base(escritor) { _csv = csv; _staging = staging; _logger = logger; }

    public override string Dimension => "Dim_Producto";
    protected override string Tabla => "dbo.Dim_Producto";
    protected override string[] Claves => new[] { "IdProductoOrigen" };
    protected override string[] Atributos => new[] { "Nombre", "Categoria" };

    protected override async Task<DataTable> PrepararAsync(CancellationToken c)
    {
        var productos = new Dictionary<string, DimProducto>();
        int descartados = 0;

        foreach (var (idCrudo, nombre, categoria) in await _csv.ProductosAsync(c))
        {
            var id = Normalizador.NormalizarId(idCrudo);
            if (id is null || productos.ContainsKey(id)) { descartados++; continue; }

            var nombreLimpio = Normalizador.Limpiar(nombre);
            var categoriaLimpia = Normalizador.Limpiar(categoria);
            productos[id] = new DimProducto(id,
                nombreLimpio is null ? $"Producto {id}" : Normalizador.ATitulo(nombreLimpio),
                categoriaLimpia is null ? SinCategoria : Normalizador.ATitulo(categoriaLimpia));
        }
        var delCatalogo = productos.Count;

        foreach (var idCrudo in await _staging.ProductosAsync(c))
        {
            var id = Normalizador.NormalizarId(idCrudo);
            if (id is not null && !productos.ContainsKey(id))
                productos[id] = new DimProducto(id, $"Producto {id}", SinCategoria);
        }

        productos[MiembroDesconocido.Id] = new DimProducto(MiembroDesconocido.Id, MiembroDesconocido.Nombre, SinCategoria);

        _logger.LogInformation("Dim_Producto: {Catalogo} del catálogo, {Otros} solo en opiniones, {Descartados} descartados",
            delCatalogo, productos.Count - delCatalogo - 1, descartados);

        var tabla = CrearTabla(("IdProductoOrigen", typeof(string)), ("Nombre", typeof(string)), ("Categoria", typeof(string)));
        foreach (var p in productos.Values)
            tabla.Rows.Add(Recortar(p.IdProductoOrigen, 50), Recortar(p.Nombre, 300), Recortar(p.Categoria, 200));
        return tabla;
    }
}
