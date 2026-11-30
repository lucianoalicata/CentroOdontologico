namespace Clinica.Dominio.Pagos;

public interface ICargoRepository
{
    Task AgregarAsync(Cargo cargo, CancellationToken ct = default);

    /// <summary>El cargo con sus ítems, cuotas y pagos.</summary>
    Task<Cargo?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    /// <summary>Cargos del paciente (incluidos los anulados) con ítems, cuotas y pagos, del más reciente al más antiguo.</summary>
    Task<IReadOnlyList<Cargo>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default);

    /// <summary>Cargos vigentes (no anulados) con saldo a cargo del paciente, con cuotas y pagos.</summary>
    Task<IReadOnlyList<Cargo>> ListarConSaldoAsync(CancellationToken ct = default);

    /// <summary>True si la entrada de historia clínica ya tiene un cargo vigente (no anulado).</summary>
    Task<bool> ExisteCargoVigenteDeEntradaAsync(int entradaHistoriaClinicaId, CancellationToken ct = default);
}
