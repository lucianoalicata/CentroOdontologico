using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Aplicacion.Odontograma.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;

namespace Clinica.Tests.Odontograma;

public class OdontogramaCasosDeUsoTests
{
    [Fact]
    public async Task ObtenerOdontograma_InicialYEvolutivo_CreaSiNoExiste()
    {
        var repo = new FakeOdontogramas();
        var pacientes = new FakeConsultaPacientesOdontograma { Activos = { 1 } };
        var usuario = new FakeUsuarioActualOdontograma { Roles = new[] { "Odontologo" } };
        var uow = new FakeUnitOfWorkOdontograma();
        var useCase = new ObtenerOdontogramaUseCase(repo, pacientes, usuario, uow);

        var inicial = await useCase.EjecutarAsync(1, TipoOdontograma.Inicial);
        var evolutivo = await useCase.EjecutarAsync(1, TipoOdontograma.Evolutivo);

        Assert.Equal(TipoOdontograma.Inicial, inicial.Tipo);
        Assert.Equal(TipoOdontograma.Evolutivo, evolutivo.Tipo);
        Assert.Equal(2, uow.Guardados);
    }

    [Fact]
    public async Task RegistrarEstadoPieza_SoloOdontologoConVinculoOpcionalHistoria_RegistraCorrectamente()
    {
        var repo = new FakeOdontogramas();
        var condicion = repo.SembrarCondicion("CAR", "Caries");
        var pacientes = new FakeConsultaPacientesOdontograma { Activos = { 7 }, Entradas = { (42, 7) } };
        var usuario = new FakeUsuarioActualOdontograma { Roles = new[] { "Odontologo" }, OdontologoId = 3 };
        var uow = new FakeUnitOfWorkOdontograma();
        var useCase = new RegistrarEstadoPiezaUseCase(repo, pacientes, usuario, uow);

        var dto = new RegistrarEstadoPiezaDto(
            PacienteId: 7,
            TipoOdontograma: TipoOdontograma.Evolutivo,
            CodigoFdi: 16,
            CondicionDentalId: condicion.Id,
            Etapa: EtapaPieza.Planificado,
            Superficie: SuperficieDental.Oclusal,
            Observaciones: "Planificada restauración",
            EntradaHistoriaClinicaId: 42);

        var resultado = await useCase.EjecutarAsync(dto);

        var pieza = Assert.Single(resultado.Piezas);
        var estado = Assert.Single(pieza.Estados);
        Assert.Equal(16, pieza.CodigoFdi);
        Assert.Equal(EtapaPieza.Planificado, estado.Etapa);
        Assert.Equal(42, estado.EntradaHistoriaClinicaId);
        Assert.Equal(1, uow.Guardados);
    }

    [Fact]
    public async Task RegistrarEstadoPieza_CuandoLaEntradaEsDeOtroPaciente_EntoncesLanzaDomainExceptionYNoGuarda()
    {
        var repo = new FakeOdontogramas();
        var condicion = repo.SembrarCondicion("CAR", "Caries");
        var pacientes = new FakeConsultaPacientesOdontograma { Activos = { 7 }, Entradas = { (42, 8) } };
        var usuario = new FakeUsuarioActualOdontograma { Roles = new[] { "Odontologo" }, OdontologoId = 3 };
        var uow = new FakeUnitOfWorkOdontograma();
        var useCase = new RegistrarEstadoPiezaUseCase(repo, pacientes, usuario, uow);

        var dto = new RegistrarEstadoPiezaDto(7, TipoOdontograma.Evolutivo, 16, condicion.Id,
            EtapaPieza.Realizado, EntradaHistoriaClinicaId: 42);

        await Assert.ThrowsAsync<DomainException>(() => useCase.EjecutarAsync(dto));
        Assert.Equal(0, uow.Guardados);
    }

    [Fact]
    public async Task RegistrarEstadoPieza_SinRolOdontologo_LanzaAccesoDenegadoException()
    {
        var repo = new FakeOdontogramas();
        var pacientes = new FakeConsultaPacientesOdontograma { Activos = { 7 } };
        var usuario = new FakeUsuarioActualOdontograma { Roles = new[] { "Secretaria" }, OdontologoId = null };
        var uow = new FakeUnitOfWorkOdontograma();
        var useCase = new RegistrarEstadoPiezaUseCase(repo, pacientes, usuario, uow);

        var dto = new RegistrarEstadoPiezaDto(7, TipoOdontograma.Inicial, 11, 1, EtapaPieza.Existente);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() => useCase.EjecutarAsync(dto));
    }

    [Fact]
    public async Task CerrarOdontogramaInicial_CierraYBloqueaFuturasModificaciones()
    {
        var repo = new FakeOdontogramas();
        var condicion = repo.SembrarCondicion();
        repo.Sembrar(5, TipoOdontograma.Inicial, cerrado: false);
        var pacientes = new FakeConsultaPacientesOdontograma { Activos = { 5 } };
        var usuario = new FakeUsuarioActualOdontograma { Roles = new[] { "Odontologo" }, OdontologoId = 2 };
        var uow = new FakeUnitOfWorkOdontograma();

        var cerrarUseCase = new CerrarOdontogramaInicialUseCase(repo, usuario, uow);
        var registrarUseCase = new RegistrarEstadoPiezaUseCase(repo, pacientes, usuario, uow);

        var cerrado = await cerrarUseCase.EjecutarAsync(new CerrarOdontogramaInicialDto(5));
        Assert.True(cerrado.EstaCerrado);

        await Assert.ThrowsAsync<DomainException>(() =>
            registrarUseCase.EjecutarAsync(new RegistrarEstadoPiezaDto(
                5, TipoOdontograma.Inicial, 11, condicion.Id, EtapaPieza.Realizado)));
    }

    [Fact]
    public async Task ObtenerHistorialPieza_DevuelveRegistrosDeLaPieza()
    {
        var repo = new FakeOdontogramas();
        var condicion = repo.SembrarCondicion("OBT", "Obturación");
        var inicial = repo.Sembrar(9, TipoOdontograma.Inicial);
        var evolutivo = repo.Sembrar(9, TipoOdontograma.Evolutivo);

        inicial.RegistrarEstadoPieza(21, condicion, EtapaPieza.Existente, SuperficieDental.Vestibular);
        evolutivo.RegistrarEstadoPieza(21, condicion, EtapaPieza.Realizado, SuperficieDental.Vestibular, entradaHistoriaClinicaId: 15);

        var pacientes = new FakeConsultaPacientesOdontograma { Activos = { 9 } };
        var usuario = new FakeUsuarioActualOdontograma { Roles = new[] { "Administrador" } };
        var useCase = new ObtenerHistorialPiezaUseCase(repo, pacientes, usuario);

        var historial = await useCase.EjecutarAsync(9, 21);

        Assert.Equal(2, historial.Count);
        Assert.All(historial, item => Assert.Equal(condicion.Id, item.CondicionDentalId));
    }
}