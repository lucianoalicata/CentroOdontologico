using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Dominio.ObrasSociales;

namespace Clinica.Aplicacion.ObrasSociales;

public static class ObrasSocialesMapeo
{
    public static ObraSocialDto ADto(ObraSocial o) =>
        new(o.Id, o.Codigo, o.Nombre, o.Modalidad, o.PorcentajeCobertura, o.UrlPortal, o.Activo);

    public static AfiliacionDto ADto(Afiliacion a, ObraSocial o) => new(
        a.Id, a.PacienteId, o.Id, o.Codigo, o.Nombre, o.Modalidad, o.PorcentajeCobertura,
        a.NumeroAfiliado, a.Plan, a.EstadoVerificacion, a.FechaVerificacion, a.DetalleVerificacion, a.PuedeFacturarse);
}
