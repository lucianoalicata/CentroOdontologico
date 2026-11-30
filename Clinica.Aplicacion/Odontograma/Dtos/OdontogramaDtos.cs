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

/// <summary>Estado actual de una pieza (en el evolutivo incluye lo que viene del inicial).</summary>
public record PiezaOdontogramaDto(
    int CodigoFdi,
    IReadOnlyList<EstadoPiezaDto> Estados
);

/// <param name="AdmiteRegistros">Si se pueden registrar estados (lo decide el dominio).</param>
/// <param name="MotivoSoloLectura">Por qué no se pueden registrar, para mostrarlo tal cual.</param>
public record OdontogramaDto(
    int Id,
    int PacienteId,
    TipoOdontograma Tipo,
    bool EstaCerrado,
    DateTime? FechaCierre,
    int? CerradoPor,
    bool AdmiteRegistros,
    string? MotivoSoloLectura,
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

/// <summary>Quitar un registro cargado por error en el odontograma inicial abierto.</summary>
public record QuitarEstadoPiezaDto(
    int PacienteId,
    int CodigoFdi,
    int EstadoPiezaId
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

/// <summary>Un registro del odontograma hecho en una atención: pieza, cara, condición, etapa y observaciones.</summary>
public record CambioOdontogramaDto(
    int EstadoPiezaId,
    TipoOdontograma TipoOdontograma,
    int CodigoFdi,
    string CondicionCodigo,
    string CondicionNombre,
    SuperficieDental? Superficie,
    EtapaPieza Etapa,
    string? Observaciones,
    DateTime FechaRegistro
);

/// <summary>Registros del odontograma asociados a una entrada de historia clínica (una atención).</summary>
public record CambiosOdontogramaAtencionDto(
    int EntradaHistoriaClinicaId,
    IReadOnlyList<CambioOdontogramaDto> Cambios
);
