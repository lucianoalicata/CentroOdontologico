using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Paneles.Dtos;
using Clinica.Aplicacion.Paneles.Puertos;
using Clinica.Aplicacion.Paneles.Servicios;
using Clinica.Dominio.Pagos;
using Clinica.Dominio.Turnos;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Paneles;

public class PanelesServiceTests
{
    private static readonly DateOnly Hoy = new(2026, 11, 30);
    private readonly FakeConsultaPaneles _consulta = new();

    private PanelesService Crear(FakeUsuarioActual usuario) =>
        new(_consulta, usuario, new FakeReloj(Hoy.ToDateTime(new TimeOnly(10, 0))));

    private static TurnoPanelDto Turno(int id, string? hora, EstadoTurno estado, int odontologoId = 1,
        int? pacienteId = null, string odontologo = "Díaz, Carolina") =>
        new(id, hora, estado, TipoTurno.Programado, pacienteId, $"Paciente {id}", odontologoId, odontologo, null);

    [Fact]
    public async Task ObtenerRecepcion_CuandoHayTurnos_EntoncesResumePorProfesionalYOrdenaLasLlegadas()
    {
        _consulta.Turnos.AddRange([
            Turno(1, "09:00", EstadoTurno.Finalizado),
            Turno(2, "11:00", EstadoTurno.Pendiente),
            Turno(3, "10:00", EstadoTurno.EnCurso),
            Turno(4, "10:30", EstadoTurno.Pendiente, odontologoId: 2, odontologo: "Alvarez, Pedro"),
            Turno(5, "12:00", EstadoTurno.Cancelado),
        ]);
        _consulta.PendientesFacturar = 3;

        var panel = await Crear(FakeUsuarioActual.Secretaria()).ObtenerRecepcionAsync();

        Assert.Equal(Hoy, panel.Fecha);
        Assert.Equal(["Alvarez, Pedro", "Díaz, Carolina"], panel.Profesionales.Select(p => p.Odontologo));
        var diaz = panel.Profesionales[1];
        Assert.Equal((4, 1, 1, 1, 1), (diaz.Total, diaz.Pendientes, diaz.EnCurso, diaz.Finalizados, diaz.Cancelados));
        Assert.Equal([3, 4, 2], panel.ProximasLlegadas.Select(t => t.TurnoId));
        Assert.Equal(3, panel.PendientesFacturar);
        Assert.Equal(Hoy.AddDays(-PanelesService.DiasPendientesFacturar), _consulta.DesdeFacturar);
        // El día de la clínica (UTC-3) empieza a las 03:00 UTC.
        Assert.Equal(new DateTime(2026, 11, 30, 3, 0, 0), _consulta.DesdeCobrosUtc);
    }

    [Fact]
    public async Task ObtenerRecepcion_CuandoAlguienLlego_EntoncesVaAntesQueLosPendientesYSeCuentaEnEspera()
    {
        _consulta.Turnos.AddRange([
            Turno(1, "09:00", EstadoTurno.Pendiente),
            Turno(2, "10:00", EstadoTurno.Pendiente) with { HoraLlegada = "09:40" },
            Turno(3, "11:00", EstadoTurno.EnCurso),
        ]);

        var panel = await Crear(FakeUsuarioActual.Secretaria()).ObtenerRecepcionAsync();

        Assert.Equal([3, 2, 1], panel.ProximasLlegadas.Select(t => t.TurnoId));
        Assert.Equal(1, panel.EnEspera);
    }

    [Fact]
    public async Task ObtenerRecepcion_CuandoEsOdontologo_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Odontologo(1)).ObtenerRecepcionAsync());
    }

    [Fact]
    public async Task ObtenerOdontologo_CuandoTienePacientesConAlertas_EntoncesLasDevuelveSoloDeLosTurnosVigentes()
    {
        _consulta.Turnos.AddRange([
            Turno(1, "09:00", EstadoTurno.Pendiente, pacienteId: 10),
            Turno(2, "10:00", EstadoTurno.Cancelado, pacienteId: 11),
            Turno(3, "11:00", EstadoTurno.Pendiente, pacienteId: 12),
            Turno(4, "12:00", EstadoTurno.Pendiente, odontologoId: 2, pacienteId: 13),
        ]);
        _consulta.Alertas[10] = "Alergia a la penicilina";
        _consulta.Alertas[11] = "Anticoagulado";
        _consulta.Alertas[13] = "Hipertenso";

        var panel = await Crear(FakeUsuarioActual.Odontologo(1)).ObtenerOdontologoAsync();

        Assert.Equal([1, 2, 3], panel.Agenda.Select(t => t.TurnoId));
        var alerta = Assert.Single(panel.Alertas);
        Assert.Equal((10, "09:00", "Alergia a la penicilina"), (alerta.PacienteId, alerta.HoraInicio, alerta.Alertas));
        Assert.Equal(1, _consulta.OdontologoRecientes);
    }

    [Fact]
    public async Task ObtenerOdontologo_CuandoEsSecretaria_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Crear(FakeUsuarioActual.Secretaria()).ObtenerOdontologoAsync());
    }

    private sealed class FakeConsultaPaneles : IConsultaPaneles
    {
        public List<TurnoPanelDto> Turnos { get; } = new();
        public Dictionary<int, string> Alertas { get; } = new();
        public int PendientesFacturar { get; set; }
        public DateOnly? DesdeFacturar { get; private set; }
        public DateTime? DesdeCobrosUtc { get; private set; }
        public int? OdontologoRecientes { get; private set; }

        public Task<IReadOnlyList<TurnoPanelDto>> TurnosDelDiaAsync(DateOnly fecha, int? odontologoId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TurnoPanelDto>>(
                Turnos.Where(t => odontologoId == null || t.OdontologoId == odontologoId).ToList());

        public Task<int> ContarPendientesFacturarAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
        {
            DesdeFacturar = desde;
            return Task.FromResult(PendientesFacturar);
        }

        public Task<CobrosDelDiaDto> CobrosAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default)
        {
            DesdeCobrosUtc = desdeUtc;
            return Task.FromResult(new CobrosDelDiaDto(1, 5000m, [new CobroPorMedioDto(MedioPago.Efectivo, 1, 5000m)]));
        }

        public Task<IReadOnlyList<PacienteRecienteDto>> PacientesRecientesAsync(
            int odontologoId, DateOnly hasta, int cantidad, CancellationToken ct = default)
        {
            OdontologoRecientes = odontologoId;
            return Task.FromResult<IReadOnlyList<PacienteRecienteDto>>([]);
        }

        public Task<IReadOnlyDictionary<int, string>> AlertasMedicasAsync(IEnumerable<int> pacienteIds, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<int, string>>(
                pacienteIds.Where(Alertas.ContainsKey).ToDictionary(id => id, id => Alertas[id]));
    }
}
