using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Pagos;

namespace Clinica.Aplicacion.Pagos.Servicios;

/// <summary>Resuelve la cobertura con la que se factura un cargo, compartido por atenciones y presupuestos.</summary>
public static class CoberturaDeCargo
{
    /// <summary>
    /// Sin afiliación, el cargo es particular. Con afiliación, debe ser del mismo paciente y estar
    /// verificada como activa: la clínica no factura a una obra social sin confirmar la cobertura.
    /// </summary>
    public static async Task<CoberturaCargo?> ResolverAsync(
        IConsultaCoberturas coberturas, int? afiliacionId, int pacienteId, CancellationToken ct)
    {
        if (afiliacionId is null)
            return null;

        var cobertura = await coberturas.ObtenerAsync(afiliacionId.Value, ct)
            ?? throw new NoEncontradoException("la afiliación");

        if (cobertura.PacienteId != pacienteId)
            throw new DomainException("La afiliación no corresponde a este paciente.");
        if (!cobertura.PuedeFacturarse)
            throw new DomainException(
                $"La afiliación a {cobertura.ObraSocialNombre} no está verificada como activa. Verificala antes de facturar.");

        return new CoberturaCargo(cobertura.ObraSocialId, cobertura.NumeroAfiliado, cobertura.Porcentaje);
    }
}
