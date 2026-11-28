using Clinica.Dominio.Comun;
using Clinica.Dominio.Odontograma;

namespace Clinica.Tests.Odontograma;

public class OdontogramaTests
{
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
            SuperficieDental.Oclusal,
            "Lesión incipiente",
            entradaHistoriaClinicaId: 5);

        Assert.Single(odontograma.Piezas);
        var pieza = Assert.Single(odontograma.Piezas);
        Assert.Equal(codigoFdi, pieza.CodigoFdi);
        Assert.Equal(EtapaPieza.Existente, estado.Etapa);
        Assert.Equal(SuperficieDental.Oclusal, estado.Superficie);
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

        odontograma.Cerrar(usuarioId: 99);

        Assert.True(odontograma.EstaCerrado);
        Assert.NotNull(odontograma.FechaCierre);
        Assert.Equal(99, odontograma.CerradoPor);

        var ex = Assert.Throws<DomainException>(() =>
            odontograma.RegistrarEstadoPieza(12, condicion, EtapaPieza.Planificado, SuperficieDental.Palatina));

        Assert.Contains("inmutable", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Cerrar_OdontogramaYaCerrado_LanzaDomainException()
    {
        var odontograma = Clinica.Dominio.Odontograma.Odontograma.CrearInicial(pacienteId: 10);
        odontograma.Cerrar(usuarioId: 1);

        Assert.Throws<DomainException>(() => odontograma.Cerrar(usuarioId: 1));
    }
}