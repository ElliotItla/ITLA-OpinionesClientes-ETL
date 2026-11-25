using System.Data;
using Microsoft.Extensions.Logging;
using OpinionesClientes.Application.Transformacion;
using OpinionesClientes.Domain.Dimensiones;

namespace OpinionesClientes.Infrastructure.Carga.Cargadores;

/// <summary>
/// Dim_Cliente: une el catálogo maestro (clients.csv) con los clientes que aparecen en las opiniones.
/// - Cliente del catálogo        → TipoCliente "Registrado", con nombre y correo.
/// - Cliente solo en opiniones   → TipoCliente "No registrado" (no hay más datos de él).
/// - Opiniones sin cliente       → miembro "Desconocido" (N/D).
/// </summary>
public class CargadorDimCliente : CargadorBase
{
    private readonly LectorCatalogosCsv _csv;
    private readonly LectorStaging _staging;
    private readonly ILogger<CargadorDimCliente> _logger;

    public CargadorDimCliente(LectorCatalogosCsv csv, LectorStaging staging, EscritorDimension escritor, ILogger<CargadorDimCliente> logger)
        : base(escritor) { _csv = csv; _staging = staging; _logger = logger; }

    public override string Dimension => "Dim_Cliente";
    protected override string Tabla => "dbo.Dim_Cliente";
    protected override string[] Claves => new[] { "IdClienteOrigen" };
    protected override string[] Atributos => new[] { "Nombre", "Email", "Pais", "RangoEdad", "TipoCliente" };

    protected override async Task<DataTable> PrepararAsync(CancellationToken c)
    {
        var clientes = new Dictionary<string, DimCliente>();
        int descartados = 0, sinEmail = 0;

        foreach (var (idCrudo, nombre, email) in await _csv.ClientesAsync(c))
        {
            var id = Normalizador.NormalizarId(idCrudo);
            if (id is null || clientes.ContainsKey(id)) { descartados++; continue; }   // sin id o repetido

            var emailLimpio = Normalizador.NormalizarEmail(email);
            if (emailLimpio is null) sinEmail++;

            var nombreLimpio = Normalizador.Limpiar(nombre);
            clientes[id] = new DimCliente(id,
                nombreLimpio is null ? $"Cliente {id}" : Normalizador.ATitulo(nombreLimpio),
                emailLimpio, null, null, "Registrado");
        }
        var registrados = clientes.Count;

        foreach (var idCrudo in await _staging.ClientesAsync(c))
        {
            var id = Normalizador.NormalizarId(idCrudo);
            if (id is not null && !clientes.ContainsKey(id))
                clientes[id] = new DimCliente(id, $"Cliente {id}", null, null, null, "No registrado");
        }

        clientes[MiembroDesconocido.Id] = new DimCliente(MiembroDesconocido.Id, MiembroDesconocido.Nombre, null, null, null, MiembroDesconocido.Nombre);

        _logger.LogInformation("Dim_Cliente: {Registrados} del catálogo, {NoRegistrados} solo en opiniones, {Descartados} descartados, {SinEmail} sin correo válido",
            registrados, clientes.Count - registrados - 1, descartados, sinEmail);

        var tabla = CrearTabla(("IdClienteOrigen", typeof(string)), ("Nombre", typeof(string)), ("Email", typeof(string)),
                               ("Pais", typeof(string)), ("RangoEdad", typeof(string)), ("TipoCliente", typeof(string)));
        foreach (var x in clientes.Values)
            tabla.Rows.Add(Recortar(x.IdClienteOrigen, 50), Recortar(x.Nombre, 300), Valor(Recortar(x.Email, 150)),
                           Valor(x.Pais), Valor(x.RangoEdad), Valor(x.TipoCliente));
        return tabla;
    }
}
