using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Odontograma.Dtos;
using Clinica.Aplicacion.Odontograma.Servicios;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Odontograma;

public class OdontogramaCasosDeUsoTests
{
    private static FakeReloj Reloj() => new(new DateTime(2026, 11, 30, 12, 0, 0));

    [Fact]
    public async Task ObtenerOdontograma_InicialYEvolutivo_CreaSiNoExiste()
    {
        var repo = new FakeOdontogramas();
        var pacientes = new FakeConsultaPacientesOdontograma { Activos = { 1 } };
        var usuario = new FakeUsuarioActualOdontograma { Roles = new[] { "Odontologo" } };
        var uow = new FakeUnitOfWorkOdontograma();
        var useCase = new ObtenerOdontogramaUseCase(repo, pacientes, usuario, uow, Reloj());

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
        repo.Sembrar(7, TipoOdontograma.Inicial, cerrado: true);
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

        var reloj = new FakeReloj(new DateTime(2026, 11, 30, 12, 0, 0));
        var cerrarUseCase = new CerrarOdontogramaInicialUseCase(repo, usuario, uow, reloj);
        var registrarUseCase = new RegistrarEstadoPiezaUseCase(repo, pacientes, usuario, uow);

        var cerrado = await cerrarUseCase.EjecutarAsync(new CerrarOdontogramaInicialDto(5));
        Assert.True(cerrado.EstaCerrado);
        Assert.False(cerrado.AdmiteRegistros);
        Assert.Equal(reloj.AhoraUtc, cerrado.FechaCierre);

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

    [Fact]
    public async Task RegistrarEstadoPieza_CuandoEsEvolutivoYElInicialNoEstaCerrado_EntoncesLanzaDomainExceptionYNoGuarda()
    {
        var repo = new FakeOdontogramas();
        var condicion = repo.SembrarCondicion();
        repo.Sembrar(7, TipoOdontograma.Inicial, cerrado: false);
        var uow = new FakeUnitOfWorkOdontograma();
        var useCase = new RegistrarEstadoPiezaUseCase(
            repo, new FakeConsultaPacientesOdontograma { Activos = { 7 } }, new FakeUsuarioActualOdontograma(), uow);

        var ex = await Assert.ThrowsAsync<DomainException>(() => useCase.EjecutarAsync(new RegistrarEstadoPiezaDto(
            7, TipoOdontograma.Evolutivo, 16, condicion.Id, EtapaPieza.Realizado, SuperficieDental.Oclusal)));

        Assert.Contains("se cierra el odontograma inicial", ex.Message);
        Assert.Equal(0, uow.Guardados);
        Assert.DoesNotContain(repo.Lista, o => o.Tipo == TipoOdontograma.Evolutivo);
    }

    [Fact]
    public async Task ObtenerOdontograma_CuandoEsElEvolutivo_EntoncesMuestraElInicialComoPuntoDePartida()
    {
        var repo = new FakeOdontogramas();
        var caries = repo.SembrarCondicion();
        var inicial = repo.Sembrar(4, TipoOdontograma.Inicial);
        inicial.RegistrarEstadoPieza(16, caries, EtapaPieza.Existente, SuperficieDental.Oclusal);
        inicial.Cerrar(1, new DateTime(2026, 11, 30, 15, 0, 0, DateTimeKind.Utc));
        var useCase = new ObtenerOdontogramaUseCase(
            repo, new FakeConsultaPacientesOdontograma { Activos = { 4 } }, new FakeUsuarioActualOdontograma(),
            new FakeUnitOfWorkOdontograma(), Reloj());

        var evolutivo = await useCase.EjecutarAsync(4, TipoOdontograma.Evolutivo);

        Assert.True(evolutivo.AdmiteRegistros);
        Assert.Null(evolutivo.MotivoSoloLectura);
        var pieza = Assert.Single(evolutivo.Piezas);
        Assert.Equal(16, pieza.CodigoFdi);
        Assert.Equal(SuperficieDental.Oclusal, Assert.Single(pieza.Estados).Superficie);
    }

    [Fact]
    public async Task ObtenerOdontograma_CuandoSePideHastaUnaFecha_EntoncesExcluyeLosRegistrosPosterioresYEsDeSoloLectura()
    {
        var repo = new FakeOdontogramas();
        var caries = repo.SembrarCondicion();
        var inicial = repo.Sembrar(4, TipoOdontograma.Inicial);
        Fechado(inicial.RegistrarEstadoPieza(16, caries, EtapaPieza.Existente, SuperficieDental.Oclusal), 1, new DateTime(2026, 11, 2, 13, 0, 0));
        inicial.Cerrar(1, new DateTime(2026, 11, 2, 14, 0, 0, DateTimeKind.Utc));
        var evolutivo = repo.Sembrar(4, TipoOdontograma.Evolutivo);
        // Registrado el 10/11 a las 23:30 en la clínica (02:30 UTC del 11/11): cuenta para el 10/11.
        Fechado(evolutivo.RegistrarEstadoPieza(16, caries, EtapaPieza.Planificado, SuperficieDental.Oclusal), 2, new DateTime(2026, 11, 11, 2, 30, 0));
        Fechado(evolutivo.RegistrarEstadoPieza(16, caries, EtapaPieza.Realizado, SuperficieDental.Oclusal), 3, new DateTime(2026, 11, 20, 15, 0, 0));
        var useCase = new ObtenerOdontogramaUseCase(
            repo, new FakeConsultaPacientesOdontograma { Activos = { 4 } }, new FakeUsuarioActualOdontograma(),
            new FakeUnitOfWorkOdontograma(), Reloj());

        var alDiez = await useCase.EjecutarAsync(4, TipoOdontograma.Evolutivo, hasta: new DateOnly(2026, 11, 10));
        var actual = await useCase.EjecutarAsync(4, TipoOdontograma.Evolutivo);

        Assert.Equal(EtapaPieza.Planificado, Assert.Single(Assert.Single(alDiez.Piezas).Estados).Etapa);
        Assert.False(alDiez.AdmiteRegistros);
        Assert.Contains("10/11/2026", alDiez.MotivoSoloLectura);
        Assert.Equal(EtapaPieza.Realizado, Assert.Single(Assert.Single(actual.Piezas).Estados).Etapa);
        Assert.True(actual.AdmiteRegistros);
    }

    /// <summary>Asigna Id y fecha de creación como lo haría la base al guardar.</summary>
    private static void Fechado(EstadoPieza estado, int id, DateTime fechaUtc)
    {
        AsignadorId.ConId(estado, id);
        typeof(Clinica.Dominio.Comun.Entidad).GetProperty(nameof(Clinica.Dominio.Comun.Entidad.FechaCreacion))!
            .SetValue(estado, DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc));
    }

    [Fact]
    public async Task ObtenerOdontograma_CuandoEsElEvolutivoSinInicialCerrado_EntoncesInformaElMotivo()
    {
        var repo = new FakeOdontogramas();
        var useCase = new ObtenerOdontogramaUseCase(
            repo, new FakeConsultaPacientesOdontograma { Activos = { 4 } }, new FakeUsuarioActualOdontograma(),
            new FakeUnitOfWorkOdontograma(), Reloj());

        var evolutivo = await useCase.EjecutarAsync(4, TipoOdontograma.Evolutivo);

        Assert.False(evolutivo.AdmiteRegistros);
        Assert.Contains("inicial", evolutivo.MotivoSoloLectura);
    }

    [Fact]
    public async Task QuitarEstadoPieza_CuandoElInicialEstaAbierto_EntoncesQuitaYGuarda()
    {
        var repo = new FakeOdontogramas();
        var caries = repo.SembrarCondicion();
        var inicial = repo.Sembrar(3, TipoOdontograma.Inicial);
        var estado = AsignadorId.ConId(
            inicial.RegistrarEstadoPieza(16, caries, EtapaPieza.Existente, SuperficieDental.Oclusal), 50);
        var uow = new FakeUnitOfWorkOdontograma();
        var useCase = new QuitarEstadoPiezaUseCase(repo, new FakeUsuarioActualOdontograma(), uow);

        var resultado = await useCase.EjecutarAsync(new QuitarEstadoPiezaDto(3, 16, estado.Id));

        Assert.Empty(resultado.Piezas);
        Assert.Equal(1, uow.Guardados);
    }

    [Fact]
    public async Task QuitarEstadoPieza_CuandoNoEsOdontologo_EntoncesLanzaAccesoDenegadoException()
    {
        var useCase = new QuitarEstadoPiezaUseCase(
            new FakeOdontogramas(),
            new FakeUsuarioActualOdontograma { Roles = ["Administrador"], OdontologoId = null },
            new FakeUnitOfWorkOdontograma());

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            useCase.EjecutarAsync(new QuitarEstadoPiezaDto(3, 16, 1)));
    }
}

public class ConsultarOdontogramaPacienteUseCaseTests
{
    private static FakeUsuarioActualOdontograma Paciente(int pacienteId) =>
        new() { Roles = ["Paciente"], OdontologoId = null, PacienteIdAsignado = pacienteId };

    [Fact]
    public async Task Ejecutar_CuandoNoTieneOdontograma_EntoncesDevuelveNullSinCrearlo()
    {
        var repo = new FakeOdontogramas();

        var resultado = await new ConsultarOdontogramaPacienteUseCase(repo, Paciente(4)).EjecutarAsync(TipoOdontograma.Inicial);

        Assert.Null(resultado);
        Assert.Empty(repo.Lista);
    }

    [Fact]
    public async Task Ejecutar_CuandoTieneElInicial_EntoncesDevuelveSusEstados()
    {
        var repo = new FakeOdontogramas();
        var caries = repo.SembrarCondicion();
        repo.Sembrar(4, TipoOdontograma.Inicial).RegistrarEstadoPieza(16, caries, EtapaPieza.Existente, SuperficieDental.Oclusal);
        repo.Sembrar(5, TipoOdontograma.Inicial).RegistrarEstadoPieza(21, caries, EtapaPieza.Existente);

        var resultado = await new ConsultarOdontogramaPacienteUseCase(repo, Paciente(4)).EjecutarAsync(TipoOdontograma.Inicial);

        Assert.Equal(16, Assert.Single(resultado!.Piezas).CodigoFdi);
    }

    [Fact]
    public async Task Ejecutar_CuandoNoEsPaciente_EntoncesLanzaAccesoDenegado()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            new ConsultarOdontogramaPacienteUseCase(new FakeOdontogramas(), new FakeUsuarioActualOdontograma())
                .EjecutarAsync(TipoOdontograma.Inicial));
    }
}
