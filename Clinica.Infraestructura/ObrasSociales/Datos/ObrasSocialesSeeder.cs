using Clinica.Dominio.ObrasSociales;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.ObrasSociales.Datos;

/// <summary>
/// Obras sociales de ejemplo SOLO para desarrollo, una por cada circuito relevado.
/// Los porcentajes son ilustrativos. Es idempotente: agrega solo los códigos que falten.
/// </summary>
public static class ObrasSocialesSeeder
{
    public static async Task SeedAsync(ClinicaDbContext db, CancellationToken ct = default)
    {
        var existentes = await db.ObrasSociales.IgnoreQueryFilters().Select(o => o.Codigo).ToListAsync(ct);
        var faltantes = ObrasSociales().Where(o => !existentes.Contains(o.Codigo)).ToList();
        if (faltantes.Count == 0)
            return;

        db.ObrasSociales.AddRange(faltantes);
        await db.SaveChangesAsync(ct);
    }

    public static IReadOnlyList<ObraSocial> ObrasSociales() =>
    [
        new("GALENO", "Galeno", ModalidadPresentacion.PlanillaCirculo, 60m),
        new("OSDE", "OSDE", ModalidadPresentacion.PortalWeb, 80m, "https://www.osde.com.ar"),
        new("SANCOR", "Sancor Salud", ModalidadPresentacion.PortalWeb, 70m, "https://www.sancorsalud.com.ar"),
    ];
}
