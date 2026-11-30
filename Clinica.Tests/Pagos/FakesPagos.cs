using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.Pagos;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Pagos;

internal class FakeCargos : ICargoRepository
{
    private int _siguienteId = 1;
    public List<Cargo> Lista { get; } = new();

    public Cargo Sembrar(Cargo cargo)
    {
        Lista.Add(AsignadorId.ConId(cargo, _siguienteId++));
        return cargo;
    }

    public Task AgregarAsync(Cargo cargo, CancellationToken ct = default)
    {
        Sembrar(cargo);
        return Task.CompletedTask;
    }

    public Task<Cargo?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<Cargo>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Cargo>>(Lista.Where(c => c.PacienteId == pacienteId).Reverse().ToList());

    public Task<bool> ExisteCargoVigenteDeEntradaAsync(int entradaHistoriaClinicaId, CancellationToken ct = default) =>
        Task.FromResult(Lista.Any(c => c.EntradaHistoriaClinicaId == entradaHistoriaClinicaId && !c.Anulado));

    public Task<IReadOnlyList<Cargo>> ListarConSaldoAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Cargo>>(Lista.Where(c => !c.Anulado && c.Saldo > 0).ToList());
}

internal class FakePresupuestos : IPresupuestoRepository
{
    private int _siguienteId = 1;
    public List<Presupuesto> Lista { get; } = new();

    public Presupuesto Sembrar(Presupuesto presupuesto)
    {
        Lista.Add(AsignadorId.ConId(presupuesto, _siguienteId++));
        return presupuesto;
    }

    public Task AgregarAsync(Presupuesto presupuesto, CancellationToken ct = default)
    {
        Sembrar(presupuesto);
        return Task.CompletedTask;
    }

    public Task<Presupuesto?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<Presupuesto>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Presupuesto>>(Lista.Where(p => p.PacienteId == pacienteId).Reverse().ToList());
}

internal class FakeConsultaAtenciones : IConsultaAtenciones
{
    public List<AtencionCobrableDto> Atenciones { get; } = new();

    public Task<AtencionCobrableDto?> ObtenerAsync(int entradaId, CancellationToken ct = default) =>
        Task.FromResult(Atenciones.FirstOrDefault(a => a.EntradaId == entradaId));

    public Task<IReadOnlyList<AtencionCobrableDto>> ListarConPrestacionesAsync(int pacienteId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AtencionCobrableDto>>(
            Atenciones.Where(a => a.PacienteId == pacienteId && a.Prestaciones.Count > 0).ToList());
}

internal class FakeConsultaCoberturas : IConsultaCoberturas
{
    public List<CoberturaDisponibleDto> Coberturas { get; } = new();

    public Task<CoberturaDisponibleDto?> ObtenerAsync(int afiliacionId, CancellationToken ct = default) =>
        Task.FromResult(Coberturas.FirstOrDefault(c => c.AfiliacionId == afiliacionId));

    public Task<IReadOnlyDictionary<int, string>> ObtenerNombresObrasSocialesAsync(IEnumerable<int> ids, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyDictionary<int, string>>(
            Coberturas.Where(c => ids.Contains(c.ObraSocialId))
                .GroupBy(c => c.ObraSocialId)
                .ToDictionary(g => g.Key, g => g.First().ObraSocialNombre));
}

internal class FakeConsultaCatalogo : IConsultaCatalogoPrestaciones
{
    public List<PrestacionCotizableDto> Prestaciones { get; } = new();

    public Task<PrestacionCotizableDto?> ObtenerActivaAsync(int prestacionId, CancellationToken ct = default) =>
        Task.FromResult(Prestaciones.FirstOrDefault(p => p.Id == prestacionId));
}

internal class FakeConsultaPresentaciones : IConsultaPresentaciones
{
    public HashSet<int> CargosPresentados { get; } = new();

    public Task<bool> CargoFuePresentadoAsync(int cargoId, CancellationToken ct = default) =>
        Task.FromResult(CargosPresentados.Contains(cargoId));
}

internal class FakeConsultaPacientesPagos : IConsultaPacientesPagos
{
    public HashSet<int> Activos { get; } = new();

    public Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default) =>
        Task.FromResult(Activos.Contains(pacienteId));
}
