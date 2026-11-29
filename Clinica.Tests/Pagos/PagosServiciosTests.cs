using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Pagos.Dtos;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Aplicacion.Pagos.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Pagos;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Pagos;

public class PagosServiciosTests
{
    private const int Paciente = 10;
    private const int Odontologo = 1;
    private static readonly DateOnly Hoy = new(2026, 11, 30);

    private readonly FakeCargos _cargos = new();
    private readonly FakePresupuestos _presupuestos = new();
    private readonly FakeConsultaAtenciones _atenciones = new();
    private readonly FakeConsultaCoberturas _coberturas = new();
    private readonly FakeConsultaCatalogo _catalogo = new();
    private readonly FakeConsultaPacientesPagos _pacientes = new();
    private readonly FakeConsultaPresentaciones _presentados = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 11, 30, 10, 0, 0));
    private readonly FakeUnitOfWork _uow = new();

    public PagosServiciosTests()
    {
        _pacientes.Activos.Add(Paciente);
        _catalogo.Prestaciones.Add(new PrestacionCotizableDto(5, "02.01", "Obturación simple", 28000m));
        _catalogo.Prestaciones.Add(new PrestacionCotizableDto(6, "04.05", "Corona", 220000m));
        _atenciones.Atenciones.Add(new AtencionCobrableDto(100, Paciente, 30, Hoy.AddDays(-2),
            [new LineaPrestacionDto("02.01", "Obturación simple", 28000m, 2, 16)]));
        _coberturas.Coberturas.Add(new CoberturaDisponibleDto(7, Paciente, 3, "OSDE", "61234561", 80m, PuedeFacturarse: true));
    }

    private CuentaCorrienteService Cuenta(FakeUsuarioActual? usuario = null) =>
        new(_cargos, _atenciones, _coberturas, _pacientes, _presentados, usuario ?? FakeUsuarioActual.Secretaria(50), _reloj, _uow);

    private PresupuestoService Presupuestos(FakeUsuarioActual usuario) =>
        new(_presupuestos, _cargos, _catalogo, _coberturas, _pacientes, usuario, _reloj, _uow);

    // ---------- Cargo de una atención ----------

    [Fact]
    public async Task GenerarCargoDeAtencion_CuandoEsParticular_EntoncesCopiaLasPrestacionesYLaFechaDeLaAtencion()
    {
        var cargo = await Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, null));

        Assert.Equal(56000m, cargo.MontoPaciente);
        Assert.Equal(Hoy.AddDays(-2), cargo.Fecha);
        Assert.Equal(30, cargo.TurnoId);
        Assert.Equal(OrigenCargo.Atencion, cargo.Origen);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task GenerarCargoDeAtencion_CuandoTieneCoberturaVerificada_EntoncesAplicaElPorcentaje()
    {
        var cargo = await Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, 7));

        Assert.Equal(44800m, cargo.MontoObraSocial);
        Assert.Equal(11200m, cargo.MontoPaciente);
        Assert.Equal("OSDE", cargo.ObraSocialNombre);
    }

    [Fact]
    public async Task GenerarCargoDeAtencion_CuandoLaAfiliacionNoEstaVerificada_EntoncesLanzaDomainException()
    {
        _coberturas.Coberturas[0] = _coberturas.Coberturas[0] with { PuedeFacturarse = false };

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, 7)));
        Assert.Contains("verific", ex.Message);
    }

    [Fact]
    public async Task GenerarCargoDeAtencion_CuandoLaAfiliacionEsDeOtroPaciente_EntoncesLanzaDomainException()
    {
        _coberturas.Coberturas[0] = _coberturas.Coberturas[0] with { PacienteId = 99 };

        await Assert.ThrowsAsync<DomainException>(() =>
            Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, 7)));
    }

    [Fact]
    public async Task GenerarCargoDeAtencion_CuandoLaAtencionYaTieneCargo_EntoncesLanzaDomainException()
    {
        await Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, null));

        await Assert.ThrowsAsync<DomainException>(() =>
            Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, null)));
    }

    [Fact]
    public async Task GenerarCargoDeAtencion_CuandoLaEntradaNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(999, null)));
    }

    [Fact]
    public async Task ListarAtencionesPendientes_CuandoUnaYaSeFacturo_EntoncesNoLaIncluye()
    {
        _atenciones.Atenciones.Add(new AtencionCobrableDto(101, Paciente, null, Hoy,
            [new LineaPrestacionDto("04.05", "Corona", 220000m, 1, 16)]));
        await Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, null));

        var pendientes = await Cuenta().ListarAtencionesPendientesAsync(Paciente);

        Assert.Equal(101, Assert.Single(pendientes).EntradaId);
    }

    // ---------- Pagos y cuenta corriente ----------

    [Fact]
    public async Task RegistrarPago_CuandoLoRegistraLaSecretaria_EntoncesGuardaElAutorYLaFechaUtc()
    {
        var cargo = await Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, null));

        var actualizado = await Cuenta(FakeUsuarioActual.Secretaria(usuarioId: 55))
            .RegistrarPagoAsync(cargo.Id, new RegistrarPagoDto(6000m, MedioPago.Transferencia));

        var pago = Assert.Single(actualizado.Pagos);
        Assert.Equal(55, pago.RegistradoPor);
        Assert.Equal(_reloj.AhoraUtc, pago.Fecha);
        Assert.Equal(50000m, actualizado.Saldo);
    }

    [Fact]
    public async Task ObtenerCuentaCorriente_CuandoHayCargosAnuladosYCuotasVencidas_EntoncesLosTotalesLosReflejan()
    {
        var cuenta = Cuenta();
        var atencion = await cuenta.GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, null));
        await cuenta.FinanciarAsync(atencion.Id, new FinanciarCargoDto(2, Hoy));
        _reloj.AhoraEnClinica = _reloj.AhoraEnClinica.AddDays(10); // vence la primera cuota, no la segunda
        await cuenta.RegistrarPagoAsync(atencion.Id, new RegistrarPagoDto(10000m, MedioPago.Efectivo));
        var manual = await cuenta.CrearCargoManualAsync(Paciente, new CrearCargoManualDto("Seña", 5000m));
        await cuenta.AnularAsync(manual.Id, new AnularCargoDto("Cargado por error"));

        var resumen = await cuenta.ObtenerCuentaCorrienteAsync(Paciente);

        Assert.Equal(56000m, resumen.TotalFacturado);
        Assert.Equal(10000m, resumen.TotalPagado);
        Assert.Equal(46000m, resumen.Saldo);
        Assert.Equal(1, resumen.CuotasVencidas);
        var cuotas = resumen.Cargos.Single(c => c.Id == atencion.Id).Cuotas;
        Assert.True(cuotas[0].Vencida);
        Assert.Equal(18000m, cuotas[0].Saldo);
        Assert.False(cuotas[1].Vencida);
    }

    [Fact]
    public async Task Financiar_CuandoElPrimerVencimientoYaPaso_EntoncesLanzaDomainException()
    {
        var cargo = await Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, null));

        await Assert.ThrowsAsync<DomainException>(() =>
            Cuenta().FinanciarAsync(cargo.Id, new FinanciarCargoDto(3, Hoy.AddDays(-1))));
    }

    [Fact]
    public async Task Anular_CuandoElCargoYaSePresentoALaObraSocial_EntoncesLanzaDomainException()
    {
        var cargo = await Cuenta().GenerarCargoDeAtencionAsync(new GenerarCargoDeAtencionDto(100, 7));
        _presentados.CargosPresentados.Add(cargo.Id);

        await Assert.ThrowsAsync<DomainException>(() => Cuenta().AnularAsync(cargo.Id, new AnularCargoDto("Error")));
        Assert.False(_cargos.Lista.Single().Anulado);
    }

    [Fact]
    public async Task ObtenerCuentaCorriente_CuandoElPacienteNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => Cuenta().ObtenerCuentaCorrienteAsync(99));
    }

    // ---------- Presupuestos ----------

    [Fact]
    public async Task CrearPresupuesto_CuandoLoArmaElOdontologo_EntoncesCopiaLosPreciosDelCatalogo()
    {
        var dto = new CrearPresupuestoDto([new ItemPresupuestoPedidoDto(5, 2, 16), new ItemPresupuestoPedidoDto(6, 1, 16)], null);

        var presupuesto = await Presupuestos(FakeUsuarioActual.Odontologo(Odontologo)).CrearAsync(Paciente, dto);

        Assert.Equal(276000m, presupuesto.Total);
        Assert.Equal(Odontologo, presupuesto.OdontologoId);
        Assert.Equal(Hoy.AddDays(30), presupuesto.Vencimiento);
    }

    [Fact]
    public async Task CrearPresupuesto_CuandoNoEsOdontologo_EntoncesLanzaAccesoDenegado()
    {
        var dto = new CrearPresupuestoDto([new ItemPresupuestoPedidoDto(5, 1, null)], null);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            Presupuestos(FakeUsuarioActual.Secretaria()).CrearAsync(Paciente, dto));
    }

    [Fact]
    public async Task CrearPresupuesto_CuandoLaPrestacionNoExiste_EntoncesLanzaNoEncontrado()
    {
        var dto = new CrearPresupuestoDto([new ItemPresupuestoPedidoDto(999, 1, null)], null);

        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Presupuestos(FakeUsuarioActual.Odontologo(Odontologo)).CrearAsync(Paciente, dto));
    }

    [Fact]
    public async Task AceptarPresupuesto_CuandoSePideFinanciar_EntoncesGeneraElCargoConLasCuotas()
    {
        var creado = await Presupuestos(FakeUsuarioActual.Odontologo(Odontologo)).CrearAsync(Paciente,
            new CrearPresupuestoDto([new ItemPresupuestoPedidoDto(6, 1, 16)], null));

        var cargo = await Presupuestos(FakeUsuarioActual.Secretaria())
            .AceptarAsync(creado.Id, new AceptarPresupuestoDto(null, 6, new DateOnly(2026, 12, 10)));

        Assert.Equal(OrigenCargo.Presupuesto, cargo.Origen);
        Assert.Equal(creado.Id, cargo.PresupuestoId);
        Assert.Equal(6, cargo.Cuotas.Count);
        Assert.Equal(EstadoPresupuesto.Aceptado, _presupuestos.Lista.Single().Estado);
    }

    [Fact]
    public async Task AceptarPresupuesto_CuandoEstaVencido_EntoncesLanzaDomainExceptionYNoGeneraCargo()
    {
        var creado = await Presupuestos(FakeUsuarioActual.Odontologo(Odontologo)).CrearAsync(Paciente,
            new CrearPresupuestoDto([new ItemPresupuestoPedidoDto(5, 1, null)], null));
        _reloj.AhoraEnClinica = _reloj.AhoraEnClinica.AddDays(31);

        await Assert.ThrowsAsync<DomainException>(() =>
            Presupuestos(FakeUsuarioActual.Secretaria()).AceptarAsync(creado.Id, new AceptarPresupuestoDto(null, null, null)));
        Assert.Empty(_cargos.Lista);
    }
}
