using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Pagos.Dtos;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Pagos;

namespace Clinica.Aplicacion.Pagos.Servicios;

/// <summary>
/// Cuenta corriente del paciente: generación de cargos (por atención o manuales), plan de
/// cuotas, pagos, anulación y resumen de lo facturado, lo pagado y lo adeudado.
/// </summary>
public class CuentaCorrienteService
{
    private const string CodigoCargoManual = "MANUAL";

    private readonly ICargoRepository _cargos;
    private readonly IConsultaAtenciones _atenciones;
    private readonly IConsultaCoberturas _coberturas;
    private readonly IConsultaPacientesPagos _pacientes;
    private readonly IConsultaPresentaciones _presentaciones;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;
    private readonly IUnitOfWork _unitOfWork;

    public CuentaCorrienteService(
        ICargoRepository cargos,
        IConsultaAtenciones atenciones,
        IConsultaCoberturas coberturas,
        IConsultaPacientesPagos pacientes,
        IConsultaPresentaciones presentaciones,
        IUsuarioActual usuario,
        IReloj reloj,
        IUnitOfWork unitOfWork)
    {
        _cargos = cargos;
        _atenciones = atenciones;
        _coberturas = coberturas;
        _pacientes = pacientes;
        _presentaciones = presentaciones;
        _usuario = usuario;
        _reloj = reloj;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.AhoraEnClinica);

    public async Task<CuentaCorrienteDto> ObtenerCuentaCorrienteAsync(int pacienteId, CancellationToken ct = default)
    {
        await ExigirPacienteAsync(pacienteId, ct);

        var cargos = await _cargos.ListarPorPacienteAsync(pacienteId, ct);
        var nombres = await NombresObrasSocialesAsync(cargos, ct);
        var dtos = cargos.Select(c => PagosMapeo.ADto(c, Hoy, nombres)).ToList();
        var vigentes = dtos.Where(c => !c.Anulado).ToList();

        return new CuentaCorrienteDto(
            pacienteId,
            TotalFacturado: vigentes.Sum(c => c.MontoPaciente),
            TotalPagado: vigentes.Sum(c => c.Pagado),
            Saldo: vigentes.Sum(c => c.Saldo),
            CuotasVencidas: vigentes.Sum(c => c.Cuotas.Count(q => q.Vencida)),
            dtos);
    }

    public async Task<IReadOnlyList<AtencionPendienteDto>> ListarAtencionesPendientesAsync(int pacienteId, CancellationToken ct = default)
    {
        await ExigirPacienteAsync(pacienteId, ct);

        var facturadas = (await _cargos.ListarPorPacienteAsync(pacienteId, ct))
            .Where(c => !c.Anulado && c.EntradaHistoriaClinicaId.HasValue)
            .Select(c => c.EntradaHistoriaClinicaId!.Value)
            .ToHashSet();

        return (await _atenciones.ListarConPrestacionesAsync(pacienteId, ct))
            .Where(a => !facturadas.Contains(a.EntradaId))
            .Select(a => new AtencionPendienteDto(a.EntradaId, a.Fecha, a.TurnoId, a.Prestaciones,
                a.Prestaciones.Sum(p => p.PrecioUnitario * p.Cantidad)))
            .ToList();
    }

    /// <summary>Factura las prestaciones de una atención, particular o con la cobertura indicada.</summary>
    public async Task<CargoDto> GenerarCargoDeAtencionAsync(GenerarCargoDeAtencionDto dto, CancellationToken ct = default)
    {
        Guard.IdValido(dto.EntradaId, "Atención");
        var atencion = await _atenciones.ObtenerAsync(dto.EntradaId, ct) ?? throw new NoEncontradoException("la atención");

        if (atencion.Prestaciones.Count == 0)
            throw new DomainException("La atención no tiene prestaciones para facturar.");
        if (await _cargos.ExisteCargoVigenteDeEntradaAsync(atencion.EntradaId, ct))
            throw new DomainException("La atención ya tiene un cargo. Para corregirlo, anulá el cargo y generá uno nuevo.");

        var cobertura = await CoberturaDeCargo.ResolverAsync(_coberturas, dto.AfiliacionId, atencion.PacienteId, ct);
        var cargo = new Cargo(
            atencion.PacienteId,
            atencion.Fecha,
            "Atención",
            OrigenCargo.Atencion,
            atencion.Prestaciones.Select(PagosMapeo.AItemCargo),
            cobertura,
            turnoId: atencion.TurnoId,
            entradaHistoriaClinicaId: atencion.EntradaId);

        await _cargos.AgregarAsync(cargo, ct);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return await ADtoAsync(cargo, ct);
    }

    /// <summary>Cargo particular por un concepto libre (por ejemplo, un material o una seña).</summary>
    public async Task<CargoDto> CrearCargoManualAsync(int pacienteId, CrearCargoManualDto dto, CancellationToken ct = default)
    {
        await ExigirPacienteAsync(pacienteId, ct);
        if (dto.Importe <= 0)
            throw new DomainException("El importe debe ser mayor a cero.");

        var concepto = Guard.Texto(dto.Concepto, LineaPrestacion.LongitudMaximaTitulo, "Concepto");
        var cargo = new Cargo(pacienteId, Hoy, concepto, OrigenCargo.Manual,
            [new ItemCargo(CodigoCargoManual, concepto, dto.Importe)]);

        await _cargos.AgregarAsync(cargo, ct);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return await ADtoAsync(cargo, ct);
    }

    public async Task<CargoDto> FinanciarAsync(int cargoId, FinanciarCargoDto dto, CancellationToken ct = default)
    {
        var cargo = await ObtenerAsync(cargoId, ct);
        if (dto.PrimerVencimiento < Hoy)
            throw new DomainException("El primer vencimiento no puede ser anterior a hoy.");

        cargo.FinanciarEnCuotas(dto.Cantidad, dto.PrimerVencimiento);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return await ADtoAsync(cargo, ct);
    }

    public async Task<CargoDto> RegistrarPagoAsync(int cargoId, RegistrarPagoDto dto, CancellationToken ct = default)
    {
        var cargo = await ObtenerAsync(cargoId, ct);
        cargo.RegistrarPago(dto.Monto, dto.Medio, _reloj.AhoraUtc, _usuario.UsuarioId);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return await ADtoAsync(cargo, ct);
    }

    public async Task<CargoDto> AnularAsync(int cargoId, AnularCargoDto dto, CancellationToken ct = default)
    {
        var cargo = await ObtenerAsync(cargoId, ct);
        if (await _presentaciones.CargoFuePresentadoAsync(cargo.Id, ct))
            throw new DomainException("El cargo ya se incluyó en una presentación a la obra social y no se puede anular.");

        cargo.Anular(dto.Motivo, _usuario.UsuarioId, _reloj.AhoraUtc);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return await ADtoAsync(cargo, ct);
    }

    private async Task<Cargo> ObtenerAsync(int cargoId, CancellationToken ct) =>
        await _cargos.ObtenerPorIdAsync(cargoId, ct) ?? throw new NoEncontradoException("el cargo");

    private async Task ExigirPacienteAsync(int pacienteId, CancellationToken ct)
    {
        Guard.IdValido(pacienteId, "Paciente");
        if (!await _pacientes.ExistePacienteActivoAsync(pacienteId, ct))
            throw new NoEncontradoException("el paciente");
    }

    private async Task<CargoDto> ADtoAsync(Cargo cargo, CancellationToken ct) =>
        PagosMapeo.ADto(cargo, Hoy, await NombresObrasSocialesAsync([cargo], ct));

    private async Task<IReadOnlyDictionary<int, string>> NombresObrasSocialesAsync(IEnumerable<Cargo> cargos, CancellationToken ct)
    {
        var ids = cargos.Where(c => c.ObraSocialId.HasValue).Select(c => c.ObraSocialId!.Value).Distinct().ToList();
        return ids.Count == 0 ? new Dictionary<int, string>() : await _coberturas.ObtenerNombresObrasSocialesAsync(ids, ct);
    }
}
