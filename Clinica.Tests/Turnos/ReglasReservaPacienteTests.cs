using Clinica.Dominio.Comun;
using Clinica.Dominio.Turnos;

namespace Clinica.Tests.Turnos;

public class ReglasReservaPacienteTests
{
    private static readonly DateTime Ahora = new(2026, 11, 30, 10, 0, 0);

    [Fact]
    public void ValidarReserva_CuandoFaltanDosHorasYTieneMenosDeTresPendientes_EntoncesLaAcepta()
    {
        ReglasReservaPaciente.ValidarReserva(Ahora.AddHours(2), Ahora, turnosPendientesDelPaciente: 2);
    }

    [Fact]
    public void ValidarReserva_CuandoFaltanMenosDeDosHoras_EntoncesLanzaDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            ReglasReservaPaciente.ValidarReserva(Ahora.AddMinutes(119), Ahora, 0));
        Assert.Contains("2 horas de anticipación", ex.Message);
    }

    [Fact]
    public void ValidarReserva_CuandoYaTieneTresPendientes_EntoncesLanzaDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            ReglasReservaPaciente.ValidarReserva(Ahora.AddDays(3), Ahora, ReglasReservaPaciente.MaximoTurnosPendientes));
        Assert.Contains("3 turnos pendientes", ex.Message);
    }

    [Fact]
    public void ValidarCancelacion_CuandoFaltanVeinticuatroHorasOMas_EntoncesLaAcepta()
    {
        ReglasReservaPaciente.ValidarCancelacion(Ahora.AddHours(24), Ahora);
        Assert.True(ReglasReservaPaciente.AdmiteCancelacion(Ahora.AddDays(5), Ahora));
    }

    [Fact]
    public void ValidarCancelacion_CuandoFaltanMenosDeVeinticuatroHoras_EntoncesLanzaDomainException()
    {
        var ex = Assert.Throws<DomainException>(() =>
            ReglasReservaPaciente.ValidarCancelacion(Ahora.AddHours(23), Ahora));
        Assert.Contains("comunicate con la clínica", ex.Message);
    }

    [Fact]
    public void SeSuperponeCon_CuandoLaFranjaSeCruzaConUnTurnoActivo_EntoncesEsTrue()
    {
        var turno = Turno.CrearProgramado(1, 10, new DateOnly(2026, 12, 2), new TimeOnly(9, 0), new TimeOnly(9, 30),
            null, OrigenCreacion.Web, 1);

        Assert.True(turno.SeSuperponeCon(new DateOnly(2026, 12, 2), new TimeOnly(9, 15), new TimeOnly(9, 45)));
        Assert.False(turno.SeSuperponeCon(new DateOnly(2026, 12, 2), new TimeOnly(9, 30), new TimeOnly(10, 0)));
        Assert.False(turno.SeSuperponeCon(new DateOnly(2026, 12, 3), new TimeOnly(9, 0), new TimeOnly(9, 30)));

        turno.Cancelar("Viaje", 1);
        Assert.False(turno.SeSuperponeCon(new DateOnly(2026, 12, 2), new TimeOnly(9, 0), new TimeOnly(9, 30)));
    }
}
