using Clinica.Dominio.Turnos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Turnos.Datos;

/// <summary>
/// Disponibilidad de ejemplo SOLO para desarrollo: a cada odontólogo sin horarios le carga una
/// semana típica (lunes a viernes por la mañana, martes y jueves también por la tarde, turnos de
/// 30 minutos), para que la agenda y la reserva en línea tengan franjas desde el primer arranque.
/// Es idempotente: no toca a los odontólogos que ya tienen horarios.
/// </summary>
public static class HorariosSeeder
{
    public static async Task SeedAsync(ClinicaDbContext db, CancellationToken ct = default)
    {
        var odontologos = await db.Odontologos.Select(o => o.Id).ToListAsync(ct);
        var conHorarios = await db.HorariosDisponibles.IgnoreQueryFilters()
            .Select(h => h.OdontologoId).Distinct().ToListAsync(ct);

        var nuevos = odontologos.Except(conHorarios).SelectMany(SemanaTipica).ToList();
        if (nuevos.Count == 0)
            return;

        db.HorariosDisponibles.AddRange(nuevos);
        await db.SaveChangesAsync(ct);
    }

    public static IEnumerable<HorarioDisponible> SemanaTipica(int odontologoId)
    {
        DiaSemana[] semana = [DiaSemana.Lunes, DiaSemana.Martes, DiaSemana.Miercoles, DiaSemana.Jueves, DiaSemana.Viernes];
        foreach (var dia in semana)
            yield return new HorarioDisponible(odontologoId, dia, new TimeOnly(9, 0), new TimeOnly(13, 0), 30);

        foreach (var dia in new[] { DiaSemana.Martes, DiaSemana.Jueves })
            yield return new HorarioDisponible(odontologoId, dia, new TimeOnly(16, 0), new TimeOnly(20, 0), 30);
    }
}
