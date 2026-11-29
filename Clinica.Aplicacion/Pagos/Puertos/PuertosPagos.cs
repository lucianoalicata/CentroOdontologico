namespace Clinica.Aplicacion.Pagos.Puertos;

/// <summary>Una prestación tal como se registró o cotizó (código, título y precio del momento).</summary>
public record LineaPrestacionDto(string Codigo, string Titulo, decimal PrecioUnitario, int Cantidad, int? PiezaDental);

/// <summary>
/// Entrada de historia clínica con sus prestaciones, para facturarla. No incluye el comentario
/// clínico: la secretaría factura sin acceder a datos clínicos.
/// </summary>
public record AtencionCobrableDto(
    int EntradaId,
    int PacienteId,
    int? TurnoId,
    DateOnly Fecha,
    IReadOnlyList<LineaPrestacionDto> Prestaciones);

/// <summary>Afiliación con los datos de cobertura que necesita la cuenta corriente.</summary>
public record CoberturaDisponibleDto(
    int AfiliacionId,
    int PacienteId,
    int ObraSocialId,
    string ObraSocialNombre,
    string NumeroAfiliado,
    decimal Porcentaje,
    bool PuedeFacturarse);

public record PrestacionCotizableDto(int Id, string Codigo, string Titulo, decimal PrecioParticular);

/// <summary>Lectura de las atenciones registradas en la historia clínica.</summary>
public interface IConsultaAtenciones
{
    Task<AtencionCobrableDto?> ObtenerAsync(int entradaId, CancellationToken ct = default);

    /// <summary>Entradas del paciente que tienen al menos una prestación, de la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<AtencionCobrableDto>> ListarConPrestacionesAsync(int pacienteId, CancellationToken ct = default);
}

/// <summary>Lectura de afiliaciones y obras sociales.</summary>
public interface IConsultaCoberturas
{
    Task<CoberturaDisponibleDto?> ObtenerAsync(int afiliacionId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<int, string>> ObtenerNombresObrasSocialesAsync(IEnumerable<int> ids, CancellationToken ct = default);
}

/// <summary>Lectura del catálogo de prestaciones activas.</summary>
public interface IConsultaCatalogoPrestaciones
{
    Task<PrestacionCotizableDto?> ObtenerActivaAsync(int prestacionId, CancellationToken ct = default);
}

/// <summary>Lectura de las presentaciones a obras sociales.</summary>
public interface IConsultaPresentaciones
{
    /// <summary>True si alguna línea del cargo ya está incluida en una presentación a la obra social.</summary>
    Task<bool> CargoFuePresentadoAsync(int cargoId, CancellationToken ct = default);
}

/// <summary>Lectura de datos de Identidad que necesita el módulo de pagos.</summary>
public interface IConsultaPacientesPagos
{
    Task<bool> ExistePacienteActivoAsync(int pacienteId, CancellationToken ct = default);
}
