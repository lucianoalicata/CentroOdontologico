using Clinica.Dominio.ObrasSociales;

namespace Clinica.Aplicacion.ObrasSociales.Dtos;

public record ObraSocialDto(
    int Id,
    string Codigo,
    string Nombre,
    ModalidadPresentacion Modalidad,
    decimal PorcentajeCobertura,
    string? UrlPortal,
    bool Activo);

public record CrearObraSocialDto(
    string Codigo,
    string Nombre,
    ModalidadPresentacion Modalidad,
    decimal PorcentajeCobertura,
    string? UrlPortal);

public record ActualizarObraSocialDto(
    string Nombre,
    ModalidadPresentacion Modalidad,
    decimal PorcentajeCobertura,
    string? UrlPortal);

/// <summary>Afiliación con los datos de su obra social que necesita la pantalla.</summary>
public record AfiliacionDto(
    int Id,
    int PacienteId,
    int ObraSocialId,
    string ObraSocialCodigo,
    string ObraSocialNombre,
    ModalidadPresentacion Modalidad,
    decimal PorcentajeCobertura,
    string NumeroAfiliado,
    string? Plan,
    EstadoVerificacion EstadoVerificacion,
    DateTime? FechaVerificacion,
    string? DetalleVerificacion,
    bool PuedeFacturarse);

public record RegistrarAfiliacionDto(int ObraSocialId, string NumeroAfiliado, string? Plan);

public record ActualizarAfiliacionDto(string NumeroAfiliado, string? Plan);
