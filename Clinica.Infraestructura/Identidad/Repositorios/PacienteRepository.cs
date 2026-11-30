using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Identidad.Repositorios;

public class PacienteRepository : IPacienteRepository
{
    private readonly ClinicaDbContext _context;

    public PacienteRepository(ClinicaDbContext context)
    {
        _context = context;
    }

    public async Task AgregarAsync(PacientePerfil paciente, CancellationToken ct = default)
    {
        await _context.Pacientes.AddAsync(paciente, ct);
    }

    public async Task<PacientePerfil?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.Pacientes
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<PacientePerfil?> ObtenerPorDniIncluyendoInactivosAsync(string dni, CancellationToken ct = default)
    {
        var dniLimpio = dni.Trim().Replace(".", "").Replace(" ", "");

        return await _context.Pacientes
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Dni == dniLimpio, ct);
    }

    public async Task<PacientePerfil?> ObtenerPorIdIncluyendoInactivosAsync(int id, CancellationToken ct = default)
    {
        return await _context.Pacientes
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<ResultadoPaginado<PacientePerfil>> BuscarPaginadoAsync(
        string? filtro,
        bool inactivos,
        int pageIndex,
        int pageSize,
        CancellationToken ct = default)
    {
        (pageIndex, pageSize) = Paginacion.Normalizar(pageIndex, pageSize);
        var criterio = CriterioBusquedaPaciente.Crear(filtro);

        // El filtro global deja solo a los activos; los dados de baja se buscan aparte.
        var query = inactivos
            ? _context.Pacientes.IgnoreQueryFilters().AsNoTracking().Where(p => !p.Activo)
            : _context.Pacientes.AsNoTracking();

        // Cada palabra debe estar en el nombre o en el apellido (en cualquier orden).
        // La intercalación de las columnas (utf8mb4_0900_ai_ci) ya ignora mayúsculas y acentos.
        foreach (var palabra in criterio.Palabras)
        {
            query = query.Where(p => p.Nombre.Contains(palabra) || p.Apellido.Contains(palabra));
        }

        // Los números se buscan en el DNI o en el teléfono sin separadores.
        if (criterio.Digitos is { } digitos)
        {
            query = query.Where(p =>
                p.Dni.Contains(digitos) ||
                p.Telefono.Replace(" ", "").Replace("-", "").Replace(".", "").Contains(digitos));
        }

        var totalItems = await query.CountAsync(ct);

        var items = await query
            .OrderBy(p => p.Apellido)
            .ThenBy(p => p.Nombre)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new ResultadoPaginado<PacientePerfil>(items, totalItems, pageIndex, pageSize);
    }
}