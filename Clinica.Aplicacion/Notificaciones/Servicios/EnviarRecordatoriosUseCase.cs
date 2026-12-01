using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Comun.Puertos;
using Clinica.Aplicacion.Identidad;
using Clinica.Aplicacion.Notificaciones.Puertos;
using Clinica.Dominio.Configuracion;
using Clinica.Dominio.Identidad;
using Clinica.Dominio.Notificaciones;

namespace Clinica.Aplicacion.Notificaciones.Servicios;

public record ResultadoRecordatoriosDto(DateOnly Fecha, int Turnos, int Enviados, int SinContacto, int Fallidos);

/// <summary>
/// Envía el recordatorio de los turnos pendientes del día siguiente. Hoy lo dispara el administrador;
/// una tarea programada puede llamar a este mismo caso de uso.
/// </summary>
public class EnviarRecordatoriosUseCase
{
    private readonly IConsultaTurnosARecordar _turnos;
    private readonly INotificador _notificador;
    private readonly IUsuarioActual _usuario;
    private readonly IReloj _reloj;
    private readonly IDatosClinicaRepository _clinica;

    public EnviarRecordatoriosUseCase(
        IConsultaTurnosARecordar turnos,
        INotificador notificador,
        IUsuarioActual usuario,
        IReloj reloj,
        IDatosClinicaRepository clinica)
    {
        _clinica = clinica;
        _turnos = turnos;
        _notificador = notificador;
        _usuario = usuario;
        _reloj = reloj;
    }

    public async Task<ResultadoRecordatoriosDto> EjecutarAsync(CancellationToken ct = default)
    {
        if (!_usuario.TieneRol(nameof(RolUsuario.Administrador)))
            throw new AccesoDenegadoException("Solo el administrador envía los recordatorios.");

        var manana = DateOnly.FromDateTime(_reloj.AhoraEnClinica).AddDays(1);
        var turnos = await _turnos.ListarAsync(manana, ct);
        var clinica = await _clinica.ObtenerAsync(ct) ?? DatosClinica.Predeterminados();

        int enviados = 0, sinContacto = 0, fallidos = 0;
        foreach (var turno in turnos)
        {
            if (string.IsNullOrWhiteSpace(turno.Email) && string.IsNullOrWhiteSpace(turno.Telefono))
            {
                sinContacto++;
                continue;
            }

            if (await _notificador.EnviarAsync(PlantillaRecordatorio.Armar(turno, clinica.Nombre, clinica.Telefono), ct))
                enviados++;
            else
                fallidos++;
        }

        return new ResultadoRecordatoriosDto(manana, turnos.Count, enviados, sinContacto, fallidos);
    }
}
