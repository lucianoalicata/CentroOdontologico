using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Turnos.Datos;

namespace Clinica.Tests.Turnos;

public class HorariosSeederTests
{
    [Fact]
    public void SemanaTipica_EntoncesCubreLunesAViernesSinSolapamientos()
    {
        var semana = HorariosSeeder.SemanaTipica(1).ToList();

        Assert.Equal(7, semana.Count);
        Assert.All(semana, h => h.ValidarQueNoSeSolapaCon(semana));
        Assert.DoesNotContain(semana, h => h.DiaSemana is DiaSemana.Sabado or DiaSemana.Domingo);
    }
}
