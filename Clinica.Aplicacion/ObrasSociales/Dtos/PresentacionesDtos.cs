using Clinica.Dominio.ObrasSociales;

namespace Clinica.Aplicacion.ObrasSociales.Dtos;

public record ArmarPresentacionDto(int ObraSocialId, int Anio, int Mes);

public record MarcarCargadoEnPortalDto(string CodigoAutorizacion);

public record RegistrarResultadoItemDto(bool Aceptado, string? Motivo);

public record ItemPresentacionDto(
    int ItemCargoId,
    int CargoId,
    int PacienteId,
    string NombrePaciente,
    string NumeroAfiliado,
    DateOnly Fecha,
    string Codigo,
    string Titulo,
    int Cantidad,
    int? PiezaDental,
    decimal Monto,
    EstadoItemPresentacion Estado,
    string? CodigoAutorizacion,
    string? MotivoRechazo);

public record PresentacionDto(
    int Id,
    int ObraSocialId,
    string ObraSocialNombre,
    ModalidadPresentacion Modalidad,
    int Anio,
    int Mes,
    EstadoPresentacion Estado,
    DateOnly? FechaPresentacion,
    int Pendientes,
    decimal TotalPresentado,
    decimal TotalAceptado,
    decimal TotalRechazado,
    IReadOnlyList<ItemPresentacionDto> Items);
