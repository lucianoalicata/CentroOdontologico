using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Odontograma;

public class OdontogramaTests
{
    private static readonly DateTime Ahora = new(2026, 11, 30, 15, 0, 0, DateTimeKind.Utc);

    private static CondicionDental CrearCondicion(
        int id = 1,
        string codigo = "CAR",
        string nombre = "Caries",
        bool porSuperficie = true,
        bool activa = true)
    {
        var condicion = new CondicionDental(codigo, nombre, porSuperficie, activa);
        typeof(Entidad).GetProperty(nameof(Entidad.Id))!.SetValue(condicion, id);
        return condicion;
    }

    [Theory]
    [InlineData(11)]
    [InlineData(18)]
    [InlineData(24)]
    [InlineData(36)]
    [InlineData(48)]
    [InlineData(51)]
    [InlineData(55)]
    [InlineData(63)]
    [InlineData(75)]
    [InlineData(85)]
    public void RegistrarEstadoPieza_ConNotacionFdiValida_RegistraPiezaYEstado(int codigoFdi)
    {
        var odontograma = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        var condicion = CrearCondicion();

        var estado = odontograma.RegistrarEstadoPieza(
            codigoFdi,
            condicion,
            EtapaPieza.Existente,
            SuperficieDental.Vestibular,
            "Lesión incipiente",
            entradaHistoriaClinicaId: 5);

        Assert.Single(odontograma.Piezas);
        var pieza = Assert.Single(odontograma.Piezas);
        Assert.Equal(codigoFdi, pieza.CodigoFdi);
        Assert.Equal(EtapaPieza.Existente, estado.Etapa);
        Assert.Equal(SuperficieDental.Vestibular, estado.Superficie);
        Assert.Equal(5, estado.EntradaHistoriaClinicaId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    [InlineData(19)]
    [InlineData(49)]
    [InlineData(56)]
    [InlineData(86)]
    [InlineData(91)]
    public void RegistrarEstadoPieza_ConNotacionFdiInvalida_LanzaDomainException(int codigoInvalido)
    {
        var odontograma = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        var condicion = CrearCondicion();

        Assert.Throws<DomainException>(() =>
            odontograma.RegistrarEstadoPieza(codigoInvalido, condicion, EtapaPieza.Planificado));
    }

    [Fact]
    public void RegistrarEstadoPieza_SoportaEtapasExistentePlanificadoYRealizado()
    {
        var odontograma = Clinica.Dominio.Odontograma.Odontograma.CrearEvolutivo(pacienteId: 10);
        var caries = CrearCondicion(id: 1, codigo: "CAR", nombre: "Caries");
        var obturacion = CrearCondicion(id: 2, codigo: "OBT", nombre: "Obturación");

        var e1 = odontograma.RegistrarEstadoPieza(16, caries, EtapaPieza.Existente, SuperficieDental.Oclusal);
        var e2 = odontograma.RegistrarEstadoPieza(16, obturacion, EtapaPieza.Planificado, SuperficieDental.Mesial);
        var e3 = odontograma.RegistrarEstadoPieza(16, obturacion, EtapaPieza.Realizado, SuperficieDental.Distal);

        Assert.Equal(EtapaPieza.Existente, e1.Etapa);
        Assert.Equal(EtapaPieza.Planificado, e2.Etapa);
        Assert.Equal(EtapaPieza.Realizado, e3.Etapa);
    }

    [Fact]
    public void OdontogramaInicial_AlCerrarse_QuedaInmutableAnteNuevosCambios()
    {
        var odontograma = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        var condicion = CrearCondicion();
        odontograma.RegistrarEstadoPieza(11, condicion, EtapaPieza.Existente, SuperficieDental.Vestibular);

        odontograma.Cerrar(usuarioId: 99, Ahora);

        Assert.True(odontograma.EstaCerrado);
        Assert.Equal(Ahora, odontograma.FechaCierre);
        Assert.Equal(99, odontograma.CerradoPor);

        var ex = Assert.Throws<DomainException>(() =>
            odontograma.RegistrarEstadoPieza(12, condicion, EtapaPieza.Planificado, SuperficieDental.Palatina));

        Assert.Contains("inmutable", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Cerrar_OdontogramaYaCerrado_LanzaDomainException()
    {
        var odontograma = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        odontograma.Cerrar(usuarioId: 1, Ahora);

        Assert.Throws<DomainException>(() => odontograma.Cerrar(usuarioId: 1, Ahora));
    }

    [Fact]
    public void Cerrar_CuandoEsElEvolutivo_EntoncesLanzaDomainException()
    {
        var evolutivo = Clinica.Dominio.Odontograma.Odontograma.CrearEvolutivo(pacienteId: 10);

        var ex = Assert.Throws<DomainException>(() => evolutivo.Cerrar(usuarioId: 1, Ahora));

        Assert.Contains("inicial", ex.Message);
        Assert.False(evolutivo.EstaCerrado);
    }

    [Theory]
    [InlineData(11, SuperficieDental.Oclusal)]
    [InlineData(53, SuperficieDental.Oclusal)]
    [InlineData(16, SuperficieDental.Incisal)]
    [InlineData(36, SuperficieDental.Palatina)]
    [InlineData(24, SuperficieDental.Lingual)]
    [InlineData(84, SuperficieDental.Palatina)]
    public void RegistrarEstadoPieza_CuandoLaSuperficieNoExisteEnLaPieza_EntoncesLanzaDomainException(
        int codigoFdi, SuperficieDental superficie)
    {
        var odontograma = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);

        var ex = Assert.Throws<DomainException>(() =>
            odontograma.RegistrarEstadoPieza(codigoFdi, CrearCondicion(), EtapaPieza.Existente, superficie));

        Assert.Contains($"La pieza {codigoFdi} no tiene superficie", ex.Message);
        Assert.Empty(odontograma.Piezas.SelectMany(p => p.Estados));
    }

    [Fact]
    public void RegistrarEstadoPieza_CuandoLaCondicionEsDePiezaCompletaYTraeSuperficie_EntoncesLanzaDomainException()
    {
        var odontograma = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        var endodoncia = CrearCondicion(codigo: "END", nombre: "Endodoncia", porSuperficie: false);

        Assert.Throws<DomainException>(() =>
            odontograma.RegistrarEstadoPieza(46, endodoncia, EtapaPieza.Realizado, SuperficieDental.Oclusal));
    }

    [Fact]
    public void RegistrarEstadoPieza_CuandoElInicialRepiteCondicionYSuperficie_EntoncesCorrigeElRegistro()
    {
        var inicial = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        var caries = CrearCondicion();

        inicial.RegistrarEstadoPieza(16, caries, EtapaPieza.Existente, SuperficieDental.Oclusal);
        inicial.RegistrarEstadoPieza(16, caries, EtapaPieza.Planificado, SuperficieDental.Oclusal, "Corrección");

        var estado = Assert.Single(Assert.Single(inicial.Piezas).Estados);
        Assert.Equal(EtapaPieza.Planificado, estado.Etapa);
        Assert.Equal("Corrección", estado.Observaciones);
    }

    [Fact]
    public void RegistrarEstadoPieza_CuandoElEvolutivoRepiteCondicionYSuperficie_EntoncesConservaElHistorial()
    {
        var evolutivo = Clinica.Dominio.Odontograma.Odontograma.CrearEvolutivo(pacienteId: 10);
        var caries = CrearCondicion();

        evolutivo.RegistrarEstadoPieza(16, caries, EtapaPieza.Planificado, SuperficieDental.Oclusal);
        evolutivo.RegistrarEstadoPieza(16, caries, EtapaPieza.Realizado, SuperficieDental.Oclusal);

        var pieza = Assert.Single(evolutivo.Piezas);
        Assert.Equal(2, pieza.Estados.Count);
        var vigente = Assert.Single(pieza.EstadosVigentes);
        Assert.Equal(EtapaPieza.Realizado, vigente.Etapa);
    }

    [Fact]
    public void EstadoActual_CuandoEsElEvolutivo_EntoncesPartedelInicialYAplicaLosRegistrosPosteriores()
    {
        var inicial = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        var evolutivo = Clinica.Dominio.Odontograma.Odontograma.CrearEvolutivo(pacienteId: 10);
        var caries = CrearCondicion(id: 1);
        var ausente = CrearCondicion(id: 2, codigo: "AUS", nombre: "Pieza ausente", porSuperficie: false);

        inicial.RegistrarEstadoPieza(16, caries, EtapaPieza.Existente, SuperficieDental.Oclusal);
        inicial.RegistrarEstadoPieza(38, ausente, EtapaPieza.Existente);
        inicial.Cerrar(usuarioId: 1, Ahora);
        evolutivo.RegistrarEstadoPieza(16, caries, EtapaPieza.Realizado, SuperficieDental.Oclusal);

        var actual = evolutivo.EstadoActual(inicial);

        Assert.Equal([16, 38], actual.Select(p => p.CodigoFdi));
        var pieza16 = Assert.Single(actual, p => p.CodigoFdi == 16);
        Assert.Equal(EtapaPieza.Realizado, Assert.Single(pieza16.Estados).Etapa);
        Assert.Equal(EtapaPieza.Existente, Assert.Single(actual, p => p.CodigoFdi == 38).Estados.Single().Etapa);
    }

    [Fact]
    public void MotivoDeSoloLectura_SegunTipoYEstado_EntoncesHabilitaSoloLoQueCorresponde()
    {
        var inicial = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        var evolutivo = Clinica.Dominio.Odontograma.Odontograma.CrearEvolutivo(pacienteId: 10);

        Assert.Null(inicial.MotivoDeSoloLectura(inicialCerrado: false));
        Assert.NotNull(evolutivo.MotivoDeSoloLectura(inicialCerrado: false));

        inicial.Cerrar(usuarioId: 1, Ahora);

        Assert.NotNull(inicial.MotivoDeSoloLectura(inicialCerrado: true));
        Assert.Null(evolutivo.MotivoDeSoloLectura(inicialCerrado: true));
    }

    [Fact]
    public void QuitarEstadoPieza_CuandoElInicialEstaAbierto_EntoncesQuitaElRegistro()
    {
        var inicial = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        var estado = AsignadorId.ConId(
            inicial.RegistrarEstadoPieza(16, CrearCondicion(), EtapaPieza.Existente, SuperficieDental.Oclusal), 7);

        inicial.QuitarEstadoPieza(16, estado.Id);

        Assert.Empty(Assert.Single(inicial.Piezas).Estados);
    }

    [Fact]
    public void QuitarEstadoPieza_CuandoEsElEvolutivo_EntoncesLanzaDomainException()
    {
        var evolutivo = Clinica.Dominio.Odontograma.Odontograma.CrearEvolutivo(pacienteId: 10);
        var estado = AsignadorId.ConId(
            evolutivo.RegistrarEstadoPieza(16, CrearCondicion(), EtapaPieza.Realizado, SuperficieDental.Oclusal), 7);

        Assert.Throws<DomainException>(() => evolutivo.QuitarEstadoPieza(16, estado.Id));
        Assert.Single(Assert.Single(evolutivo.Piezas).Estados);
    }

    [Fact]
    public void QuitarEstadoPieza_CuandoElInicialEstaCerrado_EntoncesLanzaDomainException()
    {
        var inicial = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        var estado = AsignadorId.ConId(
            inicial.RegistrarEstadoPieza(16, CrearCondicion(), EtapaPieza.Existente, SuperficieDental.Oclusal), 7);
        inicial.Cerrar(usuarioId: 1, Ahora);

        Assert.Throws<DomainException>(() => inicial.QuitarEstadoPieza(16, estado.Id));
    }
}