using Clinica.Dominio.Configuracion;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Configuracion;

public class DatosClinicaRepository : IDatosClinicaRepository
{
    private readonly ClinicaDbContext _db;

    public DatosClinicaRepository(ClinicaDbContext db) => _db = db;

    public Task<DatosClinica?> ObtenerAsync(CancellationToken ct = default) =>
        _db.DatosClinica.OrderBy(d => d.Id).FirstOrDefaultAsync(ct);

    public async Task AgregarAsync(DatosClinica datos, CancellationToken ct = default) =>
        await _db.DatosClinica.AddAsync(datos, ct);
}
