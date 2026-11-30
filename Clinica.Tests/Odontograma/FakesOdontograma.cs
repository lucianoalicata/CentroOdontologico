using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Odontograma.Puertos;
using Clinica.Dominio.Odontograma;
using Clinica.Tests.Turnos;
using OdontogramaEntidad = Clinica.Dominio.Odontograma.Odontograma;

namespace Clinica.Tests.Odontograma;

internal class FakeOdontogramas : IOdontogramaRepository
{
    private int _siguienteId = 1;
    private int _siguienteCondicionId = 1;

    public List<OdontogramaEntidad> Lista { get; } = new();
    public List<CondicionDental> Condiciones { get; } = new();

    public OdontogramaEntidad Sembrar(int pacienteId, TipoOdontograma tipo, bool cerrado = false)
    {
        var odo = tipo == TipoOdontograma.Inicial
            ? OdontogramaEntidad.CrearInicial(pacienteId)
            : OdontogramaEntidad.CrearEvolutivo(pacienteId);

        if (cerrado)
            odo.Cerrar(1, new DateTime(2026, 11, 30, 15, 0, 0, DateTimeKind.Utc));

        Lista.Add(AsignadorId.ConId(odo, _siguienteId++));
        return odo;
    }

    public CondicionDental SembrarCondicion(
        string codigo = "CAR",
        string nombre = "Caries",
        bool porSuperficie = true,
        bool activa = true)
    {
        var condicion = new CondicionDental(codigo, nombre, porSuperficie, activa);
        Condiciones.Add(AsignadorId.ConId(condicion, _siguienteCondicionId++));
        return condicion;
    }

    public Task AgregarAsync(OdontogramaEntidad odontograma, CancellationToken ct = default)
    {
        Lista.Add(AsignadorId.ConId(odontograma, _siguienteId++));
        return Task.CompletedTask;
    }

    public Task<OdontogramaEntidad?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(o => o.Id == id));

    public Task<OdontogramaEntidad?> ObtenerPorPacienteYTipoAsync(
        int pacienteId,
        TipoOdontograma tipo,
        CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(o => o.PacienteId == pacienteId && o.Tipo == tipo));

    public Task<IReadOnlyList<OdontogramaEntidad>> ListarPorPacienteAsync(
        int pacienteId,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<OdontogramaEntidad>>(
            Lista.Where(o => o.PacienteId == pacienteId).ToList());

    public Task AgregarCondicionAsync(CondicionDental condicion, CancellationToken ct = default)
    {
        Condiciones.Add(AsignadorId.ConId(condicion, _siguienteCondicionId++));
        return Task.CompletedTask;
    }

    public Task<CondicionDental?> ObtenerCondicionPorIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Condiciones.FirstOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<CondicionDental>> ListarCondicionesActivasAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<CondicionDental>>(Condiciones.Where(c => c.Activa).ToList());
}

internal class FakeConsultaPacientesOdontograma : IConsultaPacientesOdontograma
{
    public HashSet<int> Activos { get; } = new();

    public Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default) =>
        Task.FromResult(Activos.Contains(pacienteId));

    /// <summary>Pares (entrada, paciente) de historia clínica existentes.</summary>
    public HashSet<(int EntradaId, int PacienteId)> Entradas { get; } = new();

    public Task<bool> ExisteEntradaDelPacienteAsync(int entradaId, int pacienteId, CancellationToken ct = default) =>
        Task.FromResult(Entradas.Contains((entradaId, pacienteId)));
}

internal class FakeUsuarioActualOdontograma : IUsuarioActual
{
    public bool EstaAutenticado => true;
    public int UsuarioId { get; init; } = 10;
    public IReadOnlyList<string> Roles { get; init; } = new[] { "Odontologo" };
    public int? PacienteIdAsignado { get; init; }
    public int? PacienteId => PacienteIdAsignado;
    public int? OdontologoId { get; init; } = 5;
    public int? SecretariaId => null;

    public bool TieneRol(string rol) => Roles.Contains(rol, StringComparer.OrdinalIgnoreCase);
}

internal class FakeUnitOfWorkOdontograma : Clinica.Dominio.Comun.IUnitOfWork
{
    public int Guardados { get; private set; }

    public Task<int> GuardarCambiosAsync(CancellationToken ct = default)
    {
        Guardados++;
        return Task.FromResult(1);
    }
}