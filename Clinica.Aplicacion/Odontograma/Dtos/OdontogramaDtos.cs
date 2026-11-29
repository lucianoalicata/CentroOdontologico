using Clinica.Dominio.Odontograma;

namespace Clinica.Aplicacion.Odontograma.Dtos;

public record EstadoPiezaDto(
    int Id,
    int CondicionDentalId,
    string CondicionCodigo,
    string CondicionNombre,
    SuperficieDental? Superficie,
    EtapaPieza Etapa,
    string? Observaciones,
    int? EntradaHistoriaClinicaId,
    DateTime FechaCreacion
);

public record PiezaOdontogramaDto(
    int Id,
    int CodigoFdi,
    IReadOnlyList<EstadoPiezaDto> Estados
);

public record OdontogramaDto(
    int Id,
    int PacienteId,
    TipoOdontograma Tipo,
    bool EstaCerrado,
    DateTime? FechaCierre,
    int? CerradoPor,
    IReadOnlyList<PiezaOdontogramaDto> Piezas
);

public record RegistrarEstadoPiezaDto(
    int PacienteId,
    TipoOdontograma TipoOdontograma,
    int CodigoFdi,
    int CondicionDentalId,
    EtapaPieza Etapa,
    SuperficieDental? Superficie = null,
    string? Observaciones = null,
    int? EntradaHistoriaClinicaId = null
);

public record CerrarOdontogramaInicialDto(
    int PacienteId
);

public record HistorialPiezaItemDto(
    int EstadoPiezaId,
    TipoOdontograma TipoOdontograma,
    int CondicionDentalId,
    string CondicionCodigo,
    string CondicionNombre,
    SuperficieDental? Superficie,
    EtapaPieza Etapa,
    string? Observaciones,
    int? EntradaHistoriaClinicaId,
    DateTime FechaRegistro
);
/// <summary>Condición del catálogo que se puede registrar en una pieza o superficie.</summary>
public record CondicionDentalDto(int Id, string Codigo, string Nombre, bool AplicaPorSuperficie);
