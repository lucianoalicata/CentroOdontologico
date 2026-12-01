using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Aplicacion.Pagos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Pagos;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Pagos;

public class CajaServiceTests
{
    private static readonly DateOnly Hoy = new(2026, 11, 30);
    private readonly FakeCargos _cargos = new();
    private readonly FakeConsultaCaja _consulta = new();

    private CajaService Crear(FakeUsuarioActual? usuario = null) =>
        new(_consulta, _cargos, usuario ?? FakeUsuarioActual.Secretaria(), new FakeReloj(Hoy.ToDateTime(new TimeOnly(18, 0))));

    private Cargo Cargo(int pacienteId, decimal importe) =>
        _cargos.Sembrar(new Cargo(pacienteId, Hoy.AddMonths(-3), "Tratamiento", OrigenCargo.Manual,
            [new ItemCargo("MANUAL", "Tratamiento", importe, 1, null)]));

    private static MovimientoCajaDto Movimiento(int id, MedioPago medio, decimal monto) =>
        new(id, new DateTime(2026, 11, 30, 15, 0, 0), medio, monto, null, 1, "Consulta", 10, "Pérez, Juan", "Gómez, Ana");

    [Fact]
    public async Task ObtenerCaja_CuandoHayPagos_EntoncesTotalizaPorMedioYUsaElDiaDeLaClinica()
    {
        _consulta.Movimientos.AddRange([
            Movimiento(1, MedioPago.Efectivo, 1000m),
            Movimiento(2, MedioPago.Transferencia, 2500m),
            Movimiento(3, MedioPago.Efectivo, 500m),
        ]);

        var caja = await Crear().ObtenerCajaAsync(null);

        Assert.Equal(Hoy, caja.Fecha);
        Assert.Equal((3, 4000m), (caja.Cantidad, caja.Total));
        var efectivo = caja.PorMedio.Single(m => m.Medio == MedioPago.Efectivo);
        Assert.Equal((2, 1500m), (efectivo.Cantidad, efectivo.Total));
        Assert.Equal(new DateTime(2026, 11, 30, 3, 0, 0), _consulta.DesdeUtc);
    }

    [Fact]
    public async Task ObtenerCaja_CuandoLaFechaEsFutura_EntoncesLanzaDomainException()
    {
        await Assert.ThrowsAsync<DomainException>(() => Crear().ObtenerCajaAsync(Hoy.AddDays(1)));
    }

    [Fact]
    public async Task ListarSaldos_CuandoHayCuotasVencidas_EntoncesLasInformaPrimeroYFiltra()
    {
        var financiado = Cargo(10, 3000m);
        financiado.FinanciarEnCuotas(3, Hoy.AddMonths(-2)); // vencen hace 2 meses, hace 1 mes y hoy
        financiado.RegistrarPago(1000m, MedioPago.Efectivo, DateTime.UtcNow, 1); // paga la primera
        Cargo(11, 800m);
        var saldado = Cargo(12, 500m);
        saldado.RegistrarPago(500m, MedioPago.Efectivo, DateTime.UtcNow, 1);
        _consulta.Contactos[10] = new ContactoPacienteDto(10, "Pérez, Juan", "30111222", "3811111111");

        var todos = await Crear().ListarSaldosAsync(soloVencidas: false);
        var vencidos = await Crear().ListarSaldosAsync(soloVencidas: true);

        Assert.Equal([10, 11], todos.Select(s => s.PacienteId));
        var juan = todos[0];
        Assert.Equal((2000m, 1, 1000m), (juan.Saldo, juan.CuotasVencidas, juan.MontoVencido));
        Assert.Equal(Hoy.AddMonths(-1), juan.VencimientoMasAntiguo);
        Assert.Equal("Pérez, Juan", juan.Paciente);
        Assert.Equal(10, Assert.Single(vencidos).PacienteId);
    }

    [Fact]
    public async Task Operaciones_CuandoEsOdontologo_EntoncesLanzanAccesoDenegado()
    {
        var servicio = Crear(FakeUsuarioActual.Odontologo(1));

        await Assert.ThrowsAsync<AccesoDenegadoException>(() => servicio.ObtenerCajaAsync(null));
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => servicio.ListarSaldosAsync(false));
    }

    private sealed class FakeConsultaCaja : IConsultaCaja
    {
        public List<MovimientoCajaDto> Movimientos { get; } = new();
        public Dictionary<int, ContactoPacienteDto> Contactos { get; } = new();
        public DateTime? DesdeUtc { get; private set; }

        public Task<IReadOnlyList<MovimientoCajaDto>> ListarPagosAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default)
        {
            DesdeUtc = desdeUtc;
            return Task.FromResult<IReadOnlyList<MovimientoCajaDto>>(Movimientos);
        }

        public Task<IReadOnlyDictionary<int, ContactoPacienteDto>> ObtenerContactosAsync(IEnumerable<int> pacienteIds, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<int, ContactoPacienteDto>>(
                pacienteIds.Distinct().Where(Contactos.ContainsKey).ToDictionary(id => id, id => Contactos[id]));
    }
}
