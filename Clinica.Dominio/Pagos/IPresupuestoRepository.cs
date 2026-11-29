namespace Clinica.Dominio.Pagos;

public interface IPresupuestoRepository
{
    Task AgregarAsync(Presupuesto presupuesto, CancellationToken ct = default);

    /// <summary>El presupuesto con sus ítems.</summary>
    Task<Presupuesto?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    /// <summary>Presupuestos del paciente con sus ítems, del más reciente al más antiguo.</summary>
    Task<IReadOnlyList<Presupuesto>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default);
}
