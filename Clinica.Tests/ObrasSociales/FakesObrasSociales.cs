using Clinica.Aplicacion.ObrasSociales.Puertos;
using Clinica.Dominio.ObrasSociales;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.ObrasSociales;

internal class FakeObrasSociales : IObraSocialRepository
{
    private int _siguienteId = 1;
    public List<ObraSocial> Lista { get; } = new();

    public ObraSocial Sembrar(ObraSocial obraSocial)
    {
        Lista.Add(AsignadorId.ConId(obraSocial, _siguienteId++));
        return obraSocial;
    }

    public Task AgregarAsync(ObraSocial obraSocial, CancellationToken ct = default)
    {
        Sembrar(obraSocial);
        return Task.CompletedTask;
    }

    public Task<ObraSocial?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(o => o.Id == id && o.Activo));

    public Task<ObraSocial?> ObtenerPorIdIncluyendoInactivasAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(o => o.Id == id));

    public Task<ObraSocial?> ObtenerPorCodigoIncluyendoInactivasAsync(string codigo, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(o => o.Codigo == codigo.Trim().ToUpperInvariant()));

    public Task<IReadOnlyList<ObraSocial>> ListarAsync(bool incluirInactivas, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ObraSocial>>(
            Lista.Where(o => incluirInactivas || o.Activo).OrderBy(o => o.Nombre).ToList());
}

internal class FakeAfiliaciones : IAfiliacionRepository
{
    private int _siguienteId = 1;
    public List<Afiliacion> Lista { get; } = new();

    public Afiliacion Sembrar(Afiliacion afiliacion)
    {
        Lista.Add(AsignadorId.ConId(afiliacion, _siguienteId++));
        return afiliacion;
    }

    public Task AgregarAsync(Afiliacion afiliacion, CancellationToken ct = default)
    {
        Sembrar(afiliacion);
        return Task.CompletedTask;
    }

    public Task<Afiliacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(a => a.Id == id && a.Activo));

    public Task<Afiliacion?> ObtenerDelPacienteIncluyendoInactivasAsync(int pacienteId, int obraSocialId, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(a => a.PacienteId == pacienteId && a.ObraSocialId == obraSocialId));

    public Task<IReadOnlyList<Afiliacion>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Afiliacion>>(Lista.Where(a => a.PacienteId == pacienteId && a.Activo).ToList());
}

internal class FakeConsultaPacientesObrasSociales : IConsultaPacientesObrasSociales
{
    public HashSet<int> Activos { get; } = new();

    public Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default) =>
        Task.FromResult(Activos.Contains(pacienteId));
}

internal class FakeVerificador : IVerificadorAfiliacion
{
    public ResultadoVerificacion Resultado { get; set; } = new(EstadoVerificacion.Activa, "Afiliado al día");
    public (string Codigo, string Numero)? UltimaConsulta { get; private set; }

    public Task<ResultadoVerificacion> VerificarAsync(string codigoObraSocial, string numeroAfiliado, CancellationToken ct = default)
    {
        UltimaConsulta = (codigoObraSocial, numeroAfiliado);
        return Task.FromResult(Resultado);
    }
}

internal class FakePresentaciones : IPresentacionRepository
{
    private int _siguienteId = 1;
    public List<Presentacion> Lista { get; } = new();

    public Task AgregarAsync(Presentacion presentacion, CancellationToken ct = default)
    {
        Lista.Add(AsignadorId.ConId(presentacion, _siguienteId++));
        return Task.CompletedTask;
    }

    public Task<Presentacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(p => p.Id == id));

    public Task<Presentacion?> ObtenerPorPeriodoAsync(int obraSocialId, int anio, int mes, CancellationToken ct = default) =>
        Task.FromResult(Lista.FirstOrDefault(p => p.ObraSocialId == obraSocialId && p.Anio == anio && p.Mes == mes));

    public Task<IReadOnlyList<Presentacion>> ListarAsync(int? obraSocialId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Presentacion>>(
            Lista.Where(p => obraSocialId == null || p.ObraSocialId == obraSocialId).ToList());
}

internal class FakeConsultaCargosCubiertos : IConsultaCargosCubiertos
{
    public List<CargoCubiertoDto> Cargos { get; } = new();
    public (int ObraSocialId, DateOnly Desde, DateOnly Hasta)? UltimaConsulta { get; private set; }

    public Task<IReadOnlyList<CargoCubiertoDto>> ListarPendientesDePresentarAsync(
        int obraSocialId, DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        UltimaConsulta = (obraSocialId, desde, hasta);
        return Task.FromResult<IReadOnlyList<CargoCubiertoDto>>(Cargos.Where(c => c.Fecha >= desde && c.Fecha <= hasta).ToList());
    }
}
