using Clinica.Aplicacion.ObrasSociales.Puertos;
using Clinica.Infraestructura.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.ObrasSociales.Consultas;

/// <summary>Lee los cargos cubiertos (módulo Pagos) y descarta las líneas que ya están en una presentación.</summary>
public class ConsultaCargosCubiertos : IConsultaCargosCubiertos
{
    private readonly ClinicaDbContext _context;

    public ConsultaCargosCubiertos(ClinicaDbContext context) => _context = context;

    public async Task<IReadOnlyList<CargoCubiertoDto>> ListarPendientesDePresentarAsync(
        int obraSocialId, DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var presentadas = _context.ItemsPresentacion.Select(i => i.ItemCargoId);

        var filas = await _context.Cargos.AsNoTracking()
            .Where(c => c.ObraSocialId == obraSocialId && !c.Anulado && c.Fecha >= desde && c.Fecha <= hasta)
            .Join(_context.Pacientes.IgnoreQueryFilters(), c => c.PacienteId, p => p.Id, (c, p) => new
            {
                c.Id,
                c.PacienteId,
                Nombre = p.Apellido + ", " + p.Nombre,
                c.NumeroAfiliado,
                c.Fecha,
                c.MontoObraSocial,
                Lineas = c.Items
                    .Select(i => new LineaCargoCubiertoDto(i.Id, i.Codigo, i.Titulo, i.Cantidad, i.PiezaDental, i.PrecioUnitario * i.Cantidad))
                    .ToList(),
                YaPresentado = c.Items.Any(i => presentadas.Contains(i.Id)),
            })
            .OrderBy(x => x.Fecha).ThenBy(x => x.Id)
            .ToListAsync(ct);

        // Un cargo se presenta completo: si alguna línea ya se presentó, el cargo no vuelve a incluirse.
        return filas
            .Where(x => !x.YaPresentado)
            .Select(x => new CargoCubiertoDto(x.Id, x.PacienteId, x.Nombre, x.NumeroAfiliado ?? "", x.Fecha, x.MontoObraSocial, x.Lineas))
            .ToList();
    }
}
