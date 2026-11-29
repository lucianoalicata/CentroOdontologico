using Clinica.Dominio.Odontograma;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Odontograma.Datos;

/// <summary>
/// Catálogo base de condiciones dentales que usa el odontograma. Sin él no se puede registrar
/// ningún estado de pieza. Los códigos son estables: el frontend los usa para dibujar cada condición.
/// Es idempotente: agrega solo los códigos que falten (no modifica los existentes).
/// </summary>
public static class CondicionesDentalesSeeder
{
    public static async Task SeedAsync(ClinicaDbContext db, CancellationToken ct = default)
    {
        var existentes = await db.CondicionesDentales.Select(c => c.Codigo).ToListAsync(ct);
        var faltantes = Faltantes(existentes);
        if (faltantes.Count == 0)
            return;

        db.CondicionesDentales.AddRange(faltantes);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Condiciones del catálogo base cuyo código todavía no existe (sin distinguir mayúsculas).</summary>
    public static IReadOnlyList<CondicionDental> Faltantes(IEnumerable<string> codigosExistentes)
    {
        var existentes = new HashSet<string>(codigosExistentes, StringComparer.OrdinalIgnoreCase);
        return Condiciones().Where(c => !existentes.Contains(c.Codigo)).ToList();
    }

    public static IReadOnlyList<CondicionDental> Condiciones() =>
    [
        new("CAR", "Caries", aplicaPorSuperficie: true),
        new("OBT", "Obturación / Restauración", aplicaPorSuperficie: true),
        new("SEL", "Sellante", aplicaPorSuperficie: true),
        new("END", "Endodoncia", aplicaPorSuperficie: false),
        new("COR", "Corona", aplicaPorSuperficie: false),
        new("EXT", "Extracción indicada", aplicaPorSuperficie: false),
        new("AUS", "Pieza ausente", aplicaPorSuperficie: false),
        new("PFI", "Prótesis fija", aplicaPorSuperficie: false),
        new("PRE", "Prótesis removible", aplicaPorSuperficie: false),
    ];
}
