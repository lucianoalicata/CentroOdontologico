using Clinica.Infraestructura.HistoriaClinica.Datos;
using Clinica.Infraestructura.Odontograma.Datos;
using Clinica.Infraestructura.ObrasSociales.Datos;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Persistencia;

/// <summary>
/// Prepara la base al arrancar la API.
/// - En todos los entornos: aplica las migraciones pendientes (salvo que se desactive) y carga los
///   catálogos que el sistema necesita para funcionar (nomenclador, condiciones dentales y obras
///   sociales). Los seeders de catálogo son idempotentes: solo agregan lo que falta y nunca pisan
///   lo que la clínica ya modificó.
/// - Los usuarios y datos de prueba no se cargan acá: dependen del entorno (ver Program).
/// </summary>
public static class InicializadorBaseDatos
{
    public static async Task PrepararAsync(ClinicaDbContext db, bool aplicarMigraciones, CancellationToken ct = default)
    {
        if (aplicarMigraciones)
            await db.Database.MigrateAsync(ct);

        await CargarCatalogosAsync(db, ct);
    }

    public static async Task CargarCatalogosAsync(ClinicaDbContext db, CancellationToken ct = default)
    {
        await NomencladorSeeder.SeedAsync(db, ct);
        await CondicionesDentalesSeeder.SeedAsync(db, ct);
        await ObrasSocialesSeeder.SeedAsync(db, ct);
    }
}
