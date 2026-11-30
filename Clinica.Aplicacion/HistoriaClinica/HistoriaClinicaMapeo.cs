using System;
using System.Collections.Generic;
using System.Text;
using Clinica.Aplicacion.HistoriaClinica.Dtos;
using Clinica.Dominio.HistoriaClinica;

namespace Clinica.Aplicacion.HistoriaClinica;

/// <summary>Conversiones compartidas por los casos de uso de la historia clínica.</summary>
public static class HistoriaClinicaMapeo
{
    public static HistoriaClinicaDto HistoriaADto(HistoriaClinicaPaciente h) =>
        new(h.Id, h.PacienteId, h.AlertasMedicas);

    public static PrestacionRealizadaDto PrestacionADto(PrestacionRealizada p) => new(
        p.Id, p.Codigo, p.Titulo, p.PrecioUnitario, p.Cantidad, p.Subtotal, p.PiezaDental, p.MesesGarantia);

    /// <param name="corregidaPor">Id de la entrada que corrige a esta, si la hay.</param>
    /// <param name="odontologo">Nombre del profesional para mostrar.</param>
    public static EntradaHistoriaClinicaDto EntradaADto(
        EntradaHistoriaClinica e, int? corregidaPor = null, string? odontologo = null) => new(
        e.Id,
        e.HistoriaClinicaId,
        e.OdontologoId,
        e.Comentario,
        e.CorrigeEntradaId,
        corregidaPor.HasValue,
        e.FechaCreacion,
        e.Prestaciones.Select(PrestacionADto).ToList(),
        e.TurnoId,
        odontologo,
        corregidaPor);

    /// <param name="odontologoActualId">Odontólogo de la sesión, para indicar qué entradas puede corregir.</param>
    public static IReadOnlyList<EntradaHistoriaClinicaDto> EntradasADto(
        IReadOnlyList<EntradaHistoriaClinica> entradas,
        IReadOnlyDictionary<int, string>? odontologos = null,
        int? odontologoActualId = null)
    {
        var correcciones = Correcciones(entradas);
        return entradas
            .Select(e =>
            {
                int? corrector = correcciones.TryGetValue(e.Id, out var id) ? id : null;
                var dto = EntradaADto(e, corrector, odontologos?.GetValueOrDefault(e.OdontologoId));
                var puede = odontologoActualId is { } actual
                    && HistoriaClinicaPaciente.AdmiteCorreccion(e, actual, corrector.HasValue);
                return dto with { PuedeCorregir = puede };
            })
            .ToList();
    }

    /// <summary>Para cada entrada corregida, la entrada que la corrige (la más reciente si hubiera varias).</summary>
    private static Dictionary<int, int> Correcciones(IEnumerable<EntradaHistoriaClinica> entradas) =>
        entradas
            .Where(e => e.CorrigeEntradaId.HasValue)
            .GroupBy(e => e.CorrigeEntradaId!.Value)
            .ToDictionary(g => g.Key, g => g.Max(e => e.Id));

    public static IReadOnlyList<PrestacionHistorialDto> HistorialADto(IReadOnlyList<EntradaHistoriaClinica> entradas)
    {
        var corregidas = IdsCorregidos(entradas);
        return entradas
            .SelectMany(e => e.Prestaciones.Select(p => new PrestacionHistorialDto(
                e.Id, e.FechaCreacion, e.OdontologoId, p.Id, p.Codigo, p.Titulo,
                p.PrecioUnitario, p.Cantidad, p.Subtotal, p.PiezaDental, p.MesesGarantia,
                corregidas.Contains(e.Id))))
            .ToList();
    }

    private static HashSet<int> IdsCorregidos(IEnumerable<EntradaHistoriaClinica> entradas) =>
        entradas.Where(e => e.CorrigeEntradaId.HasValue).Select(e => e.CorrigeEntradaId!.Value).ToHashSet();
}