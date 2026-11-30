using Clinica.Aplicacion.HistoriaClinica.Puertos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.HistoriaClinica.Consultas;

public class ConsultaProfesionales : IConsultaProfesionales
{
    private readonly ClinicaDbContext _db;

    public ConsultaProfesionales(ClinicaDbContext db) => _db = db;

    public async Task<IReadOnlyDictionary<int, string>> ObtenerNombresOdontologosAsync(
        IEnumerable<int> odontologoIds, CancellationToken ct = default)
    {
        var ids = odontologoIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, string>();

        return await (
            from odontologo in _db.Odontologos.IgnoreQueryFilters().AsNoTracking()
            join usuario in _db.Usuarios.IgnoreQueryFilters().AsNoTracking() on odontologo.UsuarioId equals usuario.Id
            where ids.Contains(odontologo.Id)
            select new { odontologo.Id, Nombre = usuario.Apellido + ", " + usuario.Nombre }
        ).ToDictionaryAsync(o => o.Id, o => o.Nombre, ct);
    }
}
