using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Pagos.Dtos;
using Clinica.Aplicacion.Pagos.Puertos;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Pagos;

namespace Clinica.Aplicacion.Pagos.Servicios;

/// <summary>
/// Estado de cuenta del paciente que inició sesión (portal) y el inicio del pago en línea.
/// Reutiliza el cálculo de la cuenta corriente; el paciente siempre es el de la sesión.
/// </summary>
public class CuentaPacienteService
{
    private readonly CuentaCorrienteService _cuentaCorriente;
    private readonly ICargoRepository _cargos;
    private readonly IPasarelaPago _pasarela;
    private readonly IUsuarioActual _usuario;

    public CuentaPacienteService(
        CuentaCorrienteService cuentaCorriente,
        ICargoRepository cargos,
        IPasarelaPago pasarela,
        IUsuarioActual usuario)
    {
        _cuentaCorriente = cuentaCorriente;
        _cargos = cargos;
        _pasarela = pasarela;
        _usuario = usuario;
    }

    public async Task<CuentaPacienteDto> ObtenerAsync(CancellationToken ct = default)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);
        var cuenta = await _cuentaCorriente.ObtenerCuentaCorrienteAsync(pacienteId, ct);

        // Los anulados no forman parte de la deuda: el paciente ve solo los vigentes.
        var vigentes = cuenta with { Cargos = cuenta.Cargos.Where(c => !c.Anulado).ToList() };
        return new CuentaPacienteDto(vigentes, _pasarela.Habilitada);
    }

    /// <summary>Pide a la pasarela una intención de pago por el saldo de un cargo propio.</summary>
    public async Task<IntencionPagoDto> IniciarPagoEnLineaAsync(int cargoId, CancellationToken ct = default)
    {
        var pacienteId = PermisosPaciente.ExigirPacienteActual(_usuario);
        Guard.IdValido(cargoId, "Cargo");

        var cargo = await _cargos.ObtenerPorIdAsync(cargoId, ct);
        if (cargo is null || cargo.PacienteId != pacienteId)
            throw new NoEncontradoException("el cargo");
        if (cargo.Anulado)
            throw new DomainException("El cargo está anulado.");
        if (cargo.EstaSaldado)
            throw new DomainException("El cargo ya está saldado.");

        return await _pasarela.CrearIntencionAsync(
            new SolicitudPagoEnLineaDto(cargo.Id, pacienteId, cargo.Saldo, cargo.Concepto), ct);
    }
}
