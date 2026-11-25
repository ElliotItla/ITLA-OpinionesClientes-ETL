using OpinionesClientes.Domain.Entidades;

namespace OpinionesClientes.Application.Interfaces;

/// <summary>
/// Contrato común para cargar una dimensión del DataWarehouse.
/// Cada dimensión lee sus fuentes, transforma los datos y los guarda (inserta o actualiza).
/// </summary>
public interface ICargadorDimension
{
    string Dimension { get; }
    Task<ResultadoCarga> CargarAsync(CancellationToken cancelacion);
}
