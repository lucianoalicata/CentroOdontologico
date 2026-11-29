namespace Clinica.Aplicacion.ObrasSociales.Puertos;

public record LineaCargoCubiertoDto(int ItemCargoId, string Codigo, string Titulo, int Cantidad, int? PiezaDental, decimal Subtotal);

/// <summary>Cargo con cobertura (módulo Pagos) y los datos que pide la presentación.</summary>
public record CargoCubiertoDto(
    int CargoId,
    int PacienteId,
    string NombrePaciente,
    string NumeroAfiliado,
    DateOnly Fecha,
    decimal MontoObraSocial,
    IReadOnlyList<LineaCargoCubiertoDto> Lineas);

/// <summary>Lectura de los cargos cubiertos por una obra social que todavía no se presentaron.</summary>
public interface IConsultaCargosCubiertos
{
    /// <summary>Cargos vigentes de la obra social entre las fechas indicadas, solo con las líneas no presentadas.</summary>
    Task<IReadOnlyList<CargoCubiertoDto>> ListarPendientesDePresentarAsync(
        int obraSocialId, DateOnly desde, DateOnly hasta, CancellationToken ct = default);
}
