using OpinionesClientes.Domain.Entidades;

namespace OpinionesClientes.Application.Interfaces;

/// <summary>
/// Contrato común para cargar una tabla de hechos del DataWarehouse.
/// Se ejecuta después de las dimensiones, porque necesita sus claves.
/// </summary>
public interface ICargadorHechos
{
    string Tabla { get; }
    Task<ResultadoCargaHechos> CargarAsync(CancellationToken cancelacion);
}
