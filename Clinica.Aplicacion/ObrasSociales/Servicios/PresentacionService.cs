using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.ObrasSociales.Dtos;
using Clinica.Aplicacion.ObrasSociales.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.ObrasSociales;

namespace Clinica.Aplicacion.ObrasSociales.Servicios;

/// <summary>
/// Presentaciones mensuales a obras sociales: se arman con los cargos cubiertos del mes,
/// se cargan en el portal o se imprimen para el Círculo, se presentan y se registra el resultado.
/// </summary>
public class PresentacionService
{
    private readonly IPresentacionRepository _presentaciones;
    private readonly IObraSocialRepository _obrasSociales;
    private readonly IConsultaCargosCubiertos _cargos;
    private readonly IReloj _reloj;
    private readonly IUnitOfWork _unitOfWork;

    public PresentacionService(
        IPresentacionRepository presentaciones,
        IObraSocialRepository obrasSociales,
        IConsultaCargosCubiertos cargos,
        IReloj reloj,
        IUnitOfWork unitOfWork)
    {
        _presentaciones = presentaciones;
        _obrasSociales = obrasSociales;
        _cargos = cargos;
        _reloj = reloj;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.AhoraEnClinica);

    public async Task<IReadOnlyList<PresentacionDto>> ListarAsync(int? obraSocialId, CancellationToken ct = default)
    {
        var nombres = (await _obrasSociales.ListarAsync(incluirInactivas: true, ct)).ToDictionary(o => o.Id, o => o.Nombre);
        return (await _presentaciones.ListarAsync(obraSocialId, ct))
            .Select(p => ADto(p, nombres.GetValueOrDefault(p.ObraSocialId, "")))
            .ToList();
    }

    public async Task<PresentacionDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var presentacion = await ObtenerEntidadAsync(id, ct);
        return await ADtoAsync(presentacion, ct);
    }

    /// <summary>
    /// Crea la presentación del mes (o actualiza la abierta) con las prestaciones cubiertas
    /// que todavía no se presentaron. Volver a armarla suma las prestaciones nuevas.
    /// </summary>
    public async Task<PresentacionDto> ArmarAsync(ArmarPresentacionDto dto, CancellationToken ct = default)
    {
        var obraSocial = await _obrasSociales.ObtenerPorIdAsync(dto.ObraSocialId, ct)
            ?? throw new NoEncontradoException("la obra social");

        var presentacion = await _presentaciones.ObtenerPorPeriodoAsync(obraSocial.Id, dto.Anio, dto.Mes, ct);
        if (presentacion is null)
        {
            presentacion = new Presentacion(obraSocial.Id, obraSocial.Modalidad, dto.Anio, dto.Mes);
            if (new DateOnly(presentacion.Anio, presentacion.Mes, 1) > Hoy)
                throw new DomainException("No se puede armar la presentación de un mes que todavía no empezó.");
            await _presentaciones.AgregarAsync(presentacion, ct);
        }
        else if (presentacion.Estado != EstadoPresentacion.Abierta)
        {
            throw new DomainException("La presentación de ese mes ya fue presentada.");
        }

        var desde = new DateOnly(dto.Anio, dto.Mes, 1);
        var cargos = await _cargos.ListarPendientesDePresentarAsync(obraSocial.Id, desde, desde.AddMonths(1).AddDays(-1), ct);
        presentacion.AgregarItems(cargos.SelectMany(AItems));

        await _unitOfWork.GuardarCambiosAsync(ct);
        return ADto(presentacion, obraSocial.Nombre);
    }

    public Task<PresentacionDto> MarcarCargadoEnPortalAsync(
        int id, int itemCargoId, MarcarCargadoEnPortalDto dto, CancellationToken ct = default) =>
        ModificarAsync(id, p => p.MarcarCargadoEnPortal(itemCargoId, dto.CodigoAutorizacion), ct);

    public Task<PresentacionDto> PresentarAsync(int id, CancellationToken ct = default) =>
        ModificarAsync(id, p => p.Presentar(Hoy), ct);

    public Task<PresentacionDto> RegistrarResultadoAsync(
        int id, int itemCargoId, RegistrarResultadoItemDto dto, CancellationToken ct = default) =>
        ModificarAsync(id, p => p.RegistrarResultado(itemCargoId, dto.Aceptado, dto.Motivo), ct);

    private async Task<PresentacionDto> ModificarAsync(int id, Action<Presentacion> accion, CancellationToken ct)
    {
        var presentacion = await ObtenerEntidadAsync(id, ct);
        accion(presentacion);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return await ADtoAsync(presentacion, ct);
    }

    private static IEnumerable<ItemPresentacion> AItems(CargoCubiertoDto cargo)
    {
        var montos = Presentacion.RepartirMonto(cargo.MontoObraSocial, cargo.Lineas.Select(l => l.Subtotal).ToList());
        return cargo.Lineas.Select((l, i) => new ItemPresentacion(
            l.ItemCargoId, cargo.CargoId, cargo.PacienteId, cargo.NombrePaciente, cargo.NumeroAfiliado, cargo.Fecha,
            l.Codigo, l.Titulo, l.Cantidad, l.PiezaDental, montos[i]));
    }

    private async Task<Presentacion> ObtenerEntidadAsync(int id, CancellationToken ct) =>
        await _presentaciones.ObtenerPorIdAsync(id, ct) ?? throw new NoEncontradoException("la presentación");

    private async Task<PresentacionDto> ADtoAsync(Presentacion p, CancellationToken ct)
    {
        var obraSocial = await _obrasSociales.ObtenerPorIdIncluyendoInactivasAsync(p.ObraSocialId, ct);
        return ADto(p, obraSocial?.Nombre ?? "");
    }

    private static PresentacionDto ADto(Presentacion p, string nombreObraSocial) => new(
        p.Id, p.ObraSocialId, nombreObraSocial, p.Modalidad, p.Anio, p.Mes, p.Estado, p.FechaPresentacion,
        p.Items.Count(i => !i.EstaResuelto), p.TotalPresentado, p.TotalAceptado, p.TotalRechazado,
        p.Items.OrderBy(i => i.Fecha).ThenBy(i => i.NombrePaciente)
            .Select(i => new ItemPresentacionDto(
                i.ItemCargoId, i.CargoId, i.PacienteId, i.NombrePaciente, i.NumeroAfiliado, i.Fecha, i.Codigo, i.Titulo,
                i.Cantidad, i.PiezaDental, i.Monto, i.Estado, i.CodigoAutorizacion, i.MotivoRechazo))
            .ToList());
}
