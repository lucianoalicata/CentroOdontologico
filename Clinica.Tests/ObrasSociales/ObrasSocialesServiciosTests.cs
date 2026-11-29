using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Aplicacion.ObrasSociales.Puertos;
using Clinica.Aplicacion.ObrasSociales.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.ObrasSociales;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.ObrasSociales;

public class ObrasSocialesServiciosTests
{
    private const int Paciente = 10;

    private readonly FakeObrasSociales _obrasSociales = new();
    private readonly FakeAfiliaciones _afiliaciones = new();
    private readonly FakeConsultaPacientesObrasSociales _pacientes = new();
    private readonly FakeVerificador _verificador = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 11, 30, 10, 0, 0));
    private readonly FakeUnitOfWork _uow = new();
    private readonly ObraSocial _osde;

    public ObrasSocialesServiciosTests()
    {
        _pacientes.Activos.Add(Paciente);
        _osde = _obrasSociales.Sembrar(new ObraSocial("OSDE", "OSDE", ModalidadPresentacion.PortalWeb, 80m));
    }

    private ObraSocialService ObrasSociales() => new(_obrasSociales, _uow);

    private AfiliacionService Afiliaciones() =>
        new(_afiliaciones, _obrasSociales, _pacientes, _verificador, _reloj, _uow);

    // ---------- Obras sociales ----------

    [Fact]
    public async Task Crear_CuandoElCodigoYaExisteActivo_EntoncesLanzaDomainException()
    {
        var dto = new CrearObraSocialDto("osde", "OSDE 2", ModalidadPresentacion.PortalWeb, 70m, null);

        await Assert.ThrowsAsync<DomainException>(() => ObrasSociales().CrearAsync(dto));
    }

    [Fact]
    public async Task Crear_CuandoElCodigoEstaDadoDeBaja_EntoncesLaReactivaConLosDatosNuevos()
    {
        var galeno = _obrasSociales.Sembrar(new ObraSocial("GAL", "Galeno", ModalidadPresentacion.PlanillaCirculo, 50m));
        galeno.Desactivar();

        var resultado = await ObrasSociales().CrearAsync(
            new CrearObraSocialDto("GAL", "Galeno", ModalidadPresentacion.PlanillaCirculo, 60m, null));

        Assert.Equal(galeno.Id, resultado.Id);
        Assert.True(resultado.Activo);
        Assert.Equal(60m, resultado.PorcentajeCobertura);
        Assert.Equal(2, _obrasSociales.Lista.Count);
    }

    // ---------- Afiliaciones ----------

    [Fact]
    public async Task Registrar_CuandoElPacienteNoExiste_EntoncesLanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Afiliaciones().RegistrarAsync(99, new RegistrarAfiliacionDto(_osde.Id, "123456", null)));
    }

    [Fact]
    public async Task Registrar_CuandoLaObraSocialEstaDadaDeBaja_EntoncesLanzaNoEncontrado()
    {
        _osde.Desactivar();

        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            Afiliaciones().RegistrarAsync(Paciente, new RegistrarAfiliacionDto(_osde.Id, "123456", null)));
    }

    [Fact]
    public async Task Registrar_CuandoYaTieneUnaAfiliacionActivaAEsaObraSocial_EntoncesLanzaDomainException()
    {
        _afiliaciones.Sembrar(new Afiliacion(Paciente, _osde.Id, "111111", null));

        await Assert.ThrowsAsync<DomainException>(() =>
            Afiliaciones().RegistrarAsync(Paciente, new RegistrarAfiliacionDto(_osde.Id, "222222", null)));
    }

    [Fact]
    public async Task Registrar_CuandoHabiaUnaAfiliacionDadaDeBaja_EntoncesLaReactivaSinVerificar()
    {
        var anterior = _afiliaciones.Sembrar(new Afiliacion(Paciente, _osde.Id, "111111", null));
        anterior.RegistrarVerificacion(EstadoVerificacion.Activa, DateTime.UtcNow, null);
        anterior.Desactivar();

        var resultado = await Afiliaciones().RegistrarAsync(Paciente, new RegistrarAfiliacionDto(_osde.Id, "222222", "310"));

        Assert.Equal(anterior.Id, resultado.Id);
        Assert.Equal("222222", resultado.NumeroAfiliado);
        Assert.Equal(EstadoVerificacion.SinVerificar, resultado.EstadoVerificacion);
        Assert.Single(_afiliaciones.Lista);
    }

    [Fact]
    public async Task Registrar_CuandoEsNueva_EntoncesDevuelveLosDatosDeLaObraSocial()
    {
        var resultado = await Afiliaciones().RegistrarAsync(Paciente, new RegistrarAfiliacionDto(_osde.Id, "123456", "210"));

        Assert.Equal("OSDE", resultado.ObraSocialCodigo);
        Assert.Equal(ModalidadPresentacion.PortalWeb, resultado.Modalidad);
        Assert.Equal(80m, resultado.PorcentajeCobertura);
        Assert.Equal(1, _uow.Guardados);
    }

    [Fact]
    public async Task Verificar_CuandoLaObraSocialResponde_EntoncesGuardaElResultadoYLaFechaUtc()
    {
        var afiliacion = _afiliaciones.Sembrar(new Afiliacion(Paciente, _osde.Id, "123450", null));
        _verificador.Resultado = new ResultadoVerificacion(EstadoVerificacion.Suspendida, "Deuda de cuota");

        var resultado = await Afiliaciones().VerificarAsync(afiliacion.Id);

        Assert.Equal(("OSDE", "123450"), _verificador.UltimaConsulta);
        Assert.Equal(EstadoVerificacion.Suspendida, resultado.EstadoVerificacion);
        Assert.Equal(_reloj.AhoraUtc, resultado.FechaVerificacion);
        Assert.False(resultado.PuedeFacturarse);
    }

    [Fact]
    public async Task Listar_CuandoElPacienteTieneAfiliaciones_EntoncesSoloDevuelveLasActivas()
    {
        var galeno = _obrasSociales.Sembrar(new ObraSocial("GAL", "Galeno", ModalidadPresentacion.PlanillaCirculo, 60m));
        _afiliaciones.Sembrar(new Afiliacion(Paciente, _osde.Id, "111111", null));
        _afiliaciones.Sembrar(new Afiliacion(Paciente, galeno.Id, "222222", null)).Desactivar();

        var lista = await Afiliaciones().ListarPorPacienteAsync(Paciente);

        Assert.Equal("OSDE", Assert.Single(lista).ObraSocialCodigo);
    }
}
