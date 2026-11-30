using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Turnos.Dtos;
using Clinica.Aplicacion.Turnos.Puertos;
using Clinica.Dominio.Comun;

namespace Clinica.Aplicacion.Turnos.Servicios;

/// <summary>
/// Historial de turnos para el personal. La secretaría y el administrador ven todos los turnos;
/// el odontólogo, solo los suyos. El detalle es administrativo: sin datos clínicos.
/// </summary>
public class HistorialTurnosService
{
    public const int MaximoDiasRango = 92;

    private readonly IConsultaHistorialTurnos _consulta;
    private readonly IUsuarioActual _usuario;

    public HistorialTurnosService(IConsultaHistorialTurnos consulta, IUsuarioActual usuario)
    {
        _consulta = consulta;
        _usuario = usuario;
    }

    public Task<ResultadoPaginado<TurnoHistorialDto>> BuscarAsync(FiltroHistorialTurnosDto filtro, CancellationToken ct = default)
    {
        if (filtro.Hasta < filtro.Desde)
            throw new DomainException("La fecha hasta no puede ser anterior a la fecha desde.");
        if (filtro.Hasta.DayNumber - filtro.Desde.DayNumber + 1 > MaximoDiasRango)
            throw new DomainException($"El rango de fechas no puede superar los {MaximoDiasRango} días.");
        if (filtro.ObraSocialId.HasValue && filtro.Cobertura is not (null or FiltroCobertura.ObraSocial))
            throw new DomainException("La obra social solo se puede filtrar con la cobertura \"Obra social\".");

        var (pagina, tamanio) = Paginacion.Normalizar(filtro.PageIndex, filtro.PageSize);
        var efectivo = filtro with
        {
            OdontologoId = OdontologoPermitido(filtro.OdontologoId),
            Paciente = string.IsNullOrWhiteSpace(filtro.Paciente) ? null : filtro.Paciente.Trim(),
            Cobertura = filtro.ObraSocialId.HasValue ? FiltroCobertura.ObraSocial : filtro.Cobertura,
            PageIndex = pagina,
            PageSize = tamanio,
        };

        return _consulta.BuscarAsync(efectivo, ct);
    }

    public async Task<TurnoDetalleAdministrativoDto> ObtenerDetalleAsync(int turnoId, CancellationToken ct = default)
    {
        Guard.IdValido(turnoId, "Turno");
        ExigirPersonal();

        var detalle = await _consulta.ObtenerDetalleAsync(turnoId, ct)
            ?? throw new NoEncontradoException("el turno");

        if (!PermisosTurno.EsPersonal(_usuario) && _usuario.OdontologoId != detalle.Turno.OdontologoId)
            throw new AccesoDenegadoException("El turno pertenece a la agenda de otro odontólogo.");

        return detalle;
    }

    /// <summary>El personal filtra por cualquier profesional; el odontólogo queda fijo en el suyo.</summary>
    private int? OdontologoPermitido(int? pedido)
    {
        ExigirPersonal();
        if (PermisosTurno.EsPersonal(_usuario))
            return pedido;

        var propio = _usuario.OdontologoId!.Value;
        if (pedido.HasValue && pedido.Value != propio)
            throw new AccesoDenegadoException("Solo podés consultar tus propios turnos.");
        return propio;
    }

    private void ExigirPersonal()
    {
        if (PermisosTurno.EsPersonal(_usuario))
            return;
        if (PermisosTurno.EsOdontologo(_usuario) && _usuario.OdontologoId is > 0)
            return;
        throw new AccesoDenegadoException("No tenés permiso para consultar el historial de turnos.");
    }
}
