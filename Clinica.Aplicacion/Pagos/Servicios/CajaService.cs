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
/// Caja del día y pacientes con saldo pendiente o cuotas vencidas. Es información de cobros: la
/// consultan la secretaría y el administrador.
/// </summary>
public class CajaService
{
    private readonly IConsultaCaja _consulta;
    private readonly ICargoRepository _cargos;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;

    public CajaService(IConsultaCaja consulta, ICargoRepository cargos, IUsuarioActual usuario, IReloj reloj)
    {
        _consulta = consulta;
        _cargos = cargos;
        _usuario = usuario;
        _reloj = reloj;
    }

    /// <param name="fecha">Día de la caja (en la clínica); sin fecha, hoy. No puede ser futura.</param>
    public async Task<CajaDiaDto> ObtenerCajaAsync(DateOnly? fecha, CancellationToken ct = default)
    {
        ExigirCobros();
        var hoy = DateOnly.FromDateTime(_reloj.AhoraEnClinica);
        var dia = fecha ?? hoy;
        if (dia > hoy)
            throw new DomainException("No se puede consultar la caja de un día futuro.");

        var movimientos = await _consulta.ListarPagosAsync(
            _reloj.AUtc(dia.ToDateTime(TimeOnly.MinValue)),
            _reloj.AUtc(dia.AddDays(1).ToDateTime(TimeOnly.MinValue)),
            ct);

        var porMedio = movimientos
            .GroupBy(m => m.Medio)
            .OrderBy(g => g.Key)
            .Select(g => new TotalPorMedioDto(g.Key, g.Count(), g.Sum(m => m.Monto)))
            .ToList();

        return new CajaDiaDto(dia, movimientos, movimientos.Count, movimientos.Sum(m => m.Monto), porMedio);
    }

    /// <param name="soloVencidas">True para listar solo a quienes tienen cuotas vencidas impagas.</param>
    public async Task<IReadOnlyList<SaldoPacienteDto>> ListarSaldosAsync(bool soloVencidas, CancellationToken ct = default)
    {
        ExigirCobros();
        var hoy = DateOnly.FromDateTime(_reloj.AhoraEnClinica);

        var cargos = await _cargos.ListarConSaldoAsync(ct);
        var contactos = await _consulta.ObtenerContactosAsync(cargos.Select(c => c.PacienteId), ct);

        var saldos = cargos
            .GroupBy(c => c.PacienteId)
            .Select(g =>
            {
                var vencidas = g.SelectMany(c => c.EstadoDeCuotas())
                    .Where(e => !e.EstaPaga && e.Cuota.Vencimiento < hoy)
                    .ToList();
                var contacto = contactos.GetValueOrDefault(g.Key)
                    ?? new ContactoPacienteDto(g.Key, $"Paciente #{g.Key}", string.Empty, string.Empty);
                return new SaldoPacienteDto(
                    g.Key,
                    contacto.Paciente,
                    contacto.Dni,
                    contacto.Telefono,
                    g.Sum(c => c.Saldo),
                    g.Count(),
                    vencidas.Count,
                    vencidas.Sum(e => e.Saldo),
                    vencidas.Count > 0 ? vencidas.Min(e => e.Cuota.Vencimiento) : null);
            })
            .Where(s => !soloVencidas || s.CuotasVencidas > 0)
            .OrderByDescending(s => s.MontoVencido)
            .ThenByDescending(s => s.Saldo)
            .ThenBy(s => s.Paciente, StringComparer.CurrentCulture)
            .ToList();

        return saldos;
    }

    private void ExigirCobros()
    {
        if (!_usuario.TieneRol(nameof(RolUsuario.Secretaria)) && !_usuario.TieneRol(nameof(RolUsuario.Administrador)))
            throw new AccesoDenegadoException("La caja y los saldos los consultan la secretaría y el administrador.");
    }
}
