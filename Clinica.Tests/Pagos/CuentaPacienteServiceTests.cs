using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Aplicacion.Pagos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Pagos;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Pagos;

public class CuentaPacienteServiceTests
{
    private const int Paciente = 10;
    private static readonly DateOnly Hoy = new(2026, 11, 30);

    private readonly FakeCargos _cargos = new();
    private readonly FakeConsultaPacientesPagos _pacientes = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 11, 30, 10, 0, 0));
    private readonly FakePasarela _pasarela = new();

    public CuentaPacienteServiceTests() => _pacientes.Activos.Add(Paciente);

    private CuentaPacienteService Crear(FakeUsuarioActual usuario) =>
        new(new CuentaCorrienteService(_cargos, new FakeConsultaAtenciones(), new FakeConsultaCoberturas(), _pacientes,
                new FakeConsultaPresentaciones(), usuario, _reloj, new FakeUnitOfWork()),
            _cargos, _pasarela, usuario);

    private Cargo Cargo(int paciente = Paciente, decimal precio = 10000m) =>
        _cargos.Sembrar(new Cargo(paciente, Hoy, "Atención", OrigenCargo.Manual,
            [new ItemCargo("MANUAL", "Atención", precio, 1, null)]));

    [Fact]
    public async Task Obtener_CuandoHayCargosAnulados_EntoncesSoloMuestraLosVigentesYLaPasarela()
    {
        var vigente = Cargo();
        Cargo().Anular("Cargado por error", 1, DateTime.UtcNow);
        Cargo(paciente: 99);

        var cuenta = await Crear(FakeUsuarioActual.Paciente(Paciente)).ObtenerAsync();

        Assert.Equal(vigente.Id, Assert.Single(cuenta.Cuenta.Cargos).Id);
        Assert.Equal(10000m, cuenta.Cuenta.Saldo);
        Assert.False(cuenta.PagoEnLineaDisponible);
    }

    [Fact]
    public async Task IniciarPagoEnLinea_CuandoLaPasarelaEstaHabilitada_EntoncesPideElSaldoDelCargo()
    {
        _pasarela.Habilitada = true;
        var cargo = Cargo(precio: 25000m);
        cargo.RegistrarPago(5000m, MedioPago.Efectivo, DateTime.UtcNow, 1);

        var intencion = await Crear(FakeUsuarioActual.Paciente(Paciente)).IniciarPagoEnLineaAsync(cargo.Id);

        Assert.Equal("https://pago.test/1", intencion.UrlPago);
        Assert.Equal(20000m, _pasarela.Ultima?.Monto);
        Assert.Equal(Paciente, _pasarela.Ultima?.PacienteId);
    }

    [Fact]
    public async Task IniciarPagoEnLinea_CuandoElCargoEsDeOtroPaciente_EntoncesLanzaNoEncontrado()
    {
        var ajeno = Cargo(paciente: 99);

        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).IniciarPagoEnLineaAsync(ajeno.Id));
    }

    [Fact]
    public async Task IniciarPagoEnLinea_CuandoElCargoEstaSaldado_EntoncesLanzaDomainException()
    {
        _pasarela.Habilitada = true;
        var cargo = Cargo();
        cargo.RegistrarPago(10000m, MedioPago.Efectivo, DateTime.UtcNow, 1);

        await Assert.ThrowsAsync<DomainException>(() =>
            Crear(FakeUsuarioActual.Paciente(Paciente)).IniciarPagoEnLineaAsync(cargo.Id));
        Assert.Null(_pasarela.Ultima);
    }

    [Fact]
    public async Task Obtener_CuandoNoEsPaciente_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => Crear(FakeUsuarioActual.Secretaria()).ObtenerAsync());
    }

    private sealed class FakePasarela : IPasarelaPago
    {
        public bool Habilitada { get; set; }
        public SolicitudPagoEnLineaDto? Ultima { get; private set; }

        public Task<IntencionPagoDto> CrearIntencionAsync(SolicitudPagoEnLineaDto solicitud, CancellationToken ct = default)
        {
            Ultima = solicitud;
            return Task.FromResult(new IntencionPagoDto($"https://pago.test/{solicitud.CargoId}", "REF-1"));
        }
    }
}
