using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Pagos.Dtos;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Identidad;
using Clinica.Dominio.Pagos;

namespace Clinica.Aplicacion.Pagos.Servicios;

/// <summary>
/// Presupuestos de tratamiento. Los arma el odontólogo con prestaciones del catálogo; si el
/// paciente acepta, se genera el cargo (particular o con cobertura) y, si lo pide, las cuotas.
/// </summary>
public class PresupuestoService
{
    private readonly IPresupuestoRepository _presupuestos;
    private readonly ICargoRepository _cargos;
    private readonly IConsultaCatalogoPrestaciones _catalogo;
    private readonly IConsultaCoberturas _coberturas;
    private readonly IConsultaPacientesPagos _pacientes;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;
    private readonly IUnitOfWork _unitOfWork;

    public PresupuestoService(
        IPresupuestoRepository presupuestos,
        ICargoRepository cargos,
        IConsultaCatalogoPrestaciones catalogo,
        IConsultaCoberturas coberturas,
        IConsultaPacientesPagos pacientes,
        IUsuarioActual usuario,
        IReloj reloj,
        IUnitOfWork unitOfWork)
    {
        _presupuestos = presupuestos;
        _cargos = cargos;
        _catalogo = catalogo;
        _coberturas = coberturas;
        _pacientes = pacientes;
        _usuario = usuario;
        _reloj = reloj;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.AhoraEnClinica);

    public async Task<IReadOnlyList<PresupuestoDto>> ListarPorPacienteAsync(int pacienteId, CancellationToken ct = default)
    {
        await ExigirPacienteAsync(pacienteId, ct);
        return (await _presupuestos.ListarPorPacienteAsync(pacienteId, ct)).Select(p => PagosMapeo.ADto(p, Hoy)).ToList();
    }

    public async Task<PresupuestoDto> CrearAsync(int pacienteId, CrearPresupuestoDto dto, CancellationToken ct = default)
    {
        if (!_usuario.TieneRol(nameof(RolUsuario.Odontologo)) || _usuario.OdontologoId is not { } odontologoId)
            throw new AccesoDenegadoException("Solo un odontólogo puede armar presupuestos.");
        await ExigirPacienteAsync(pacienteId, ct);

        var items = new List<ItemPresupuesto>();
        foreach (var pedido in dto.Items ?? [])
        {
            var prestacion = await _catalogo.ObtenerActivaAsync(pedido.PrestacionId, ct)
                ?? throw new NoEncontradoException("la prestación");
            items.Add(new ItemPresupuesto(
                prestacion.Codigo, prestacion.Titulo, prestacion.PrecioParticular, pedido.Cantidad, pedido.PiezaDental));
        }

        var presupuesto = new Presupuesto(pacienteId, odontologoId, Hoy, items, dto.Observaciones);
        await _presupuestos.AgregarAsync(presupuesto, ct);
        await _unitOfWork.GuardarCambiosAsync(ct);
        return PagosMapeo.ADto(presupuesto, Hoy);
    }

    /// <summary>Acepta el presupuesto y genera su cargo; todo se guarda junto o no se guarda nada.</summary>
    public async Task<CargoDto> AceptarAsync(int presupuestoId, AceptarPresupuestoDto dto, CancellationToken ct = default)
    {
        var presupuesto = await ObtenerAsync(presupuestoId, ct);
        var cobertura = await CoberturaDeCargo.ResolverAsync(_coberturas, dto.AfiliacionId, presupuesto.PacienteId, ct);

        presupuesto.Aceptar(Hoy);
        var cargo = new Cargo(presupuesto.PacienteId, Hoy, $"Presupuesto N.º {presupuesto.Id}", OrigenCargo.Presupuesto,
            presupuesto.ItemsParaCargo(), cobertura, presupuestoId: presupuesto.Id);

        if (dto.Cuotas is { } cuotas)
            cargo.FinanciarEnCuotas(cuotas, dto.PrimerVencimiento ?? Hoy.AddMonths(1));

        await _cargos.AgregarAsync(cargo, ct);
        await _unitOfWork.GuardarCambiosAsync(ct);

        var nombres = cargo.ObraSocialId is { } os
            ? await _coberturas.ObtenerNombresObrasSocialesAsync([os], ct)
            : new Dictionary<int, string>();
        return PagosMapeo.ADto(cargo, Hoy, nombres);
    }

    public async Task<PresupuestoDto> RechazarAsync(int presupuestoId, CancellationToken ct = default)
    {
        var presupuesto = await ObtenerAsync(presupuestoId, ct);
        presupuesto.Rechazar();
        await _unitOfWork.GuardarCambiosAsync(ct);
        return PagosMapeo.ADto(presupuesto, Hoy);
    }

    private async Task<Presupuesto> ObtenerAsync(int presupuestoId, CancellationToken ct) =>
        await _presupuestos.ObtenerPorIdAsync(presupuestoId, ct) ?? throw new NoEncontradoException("el presupuesto");

    private async Task ExigirPacienteAsync(int pacienteId, CancellationToken ct)
    {
        Guard.IdValido(pacienteId, "Paciente");
        if (!await _pacientes.ExistePacienteActivoAsync(pacienteId, ct))
            throw new NoEncontradoException("el paciente");
    }
}
