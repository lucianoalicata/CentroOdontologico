using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Notificaciones.Puertos;
using Clinica.Aplicacion.Notificaciones.Servicios;
using Clinica.Dominio.Notificaciones;
using Clinica.Tests.Turnos;

namespace Clinica.Tests.Notificaciones;

public class RecordatoriosTests
{
    private static readonly DateOnly Manana = new(2026, 12, 1);

    private static TurnoARecordar Turno(int id, string? telefono = "3815550000", string? email = null) =>
        new(id, 10 + id, "Juan", telefono, email, Manana, new TimeOnly(9, 30), "Carolina Díaz");

    [Fact]
    public void Armar_CuandoHayUnTurno_EntoncesIncluyeDiaHoraYProfesional()
    {
        var mensaje = PlantillaRecordatorio.Armar(Turno(1, email: "juan@correo.test"));

        Assert.Contains("martes 1 de diciembre", mensaje.Texto);
        Assert.Contains("09:30", mensaje.Texto);
        Assert.Contains("Carolina Díaz", mensaje.Texto);
        Assert.Equal("juan@correo.test", mensaje.Email);
        Assert.StartsWith("Recordatorio de turno", mensaje.Asunto);
    }

    [Fact]
    public async Task Enviar_CuandoHayTurnosManana_EntoncesNotificaALosQueTienenContacto()
    {
        var consulta = new FakeTurnosARecordar { Turnos = { Turno(1), Turno(2, telefono: null), Turno(3, email: "a@b.test") } };
        var notificador = new FakeNotificador();
        var useCase = new EnviarRecordatoriosUseCase(consulta, notificador, FakeUsuarioActual.Administrador(),
            new FakeReloj(new DateTime(2026, 11, 30, 18, 0, 0)));

        var resultado = await useCase.EjecutarAsync();

        Assert.Equal(Manana, consulta.FechaConsultada);
        Assert.Equal(new ResultadoRecordatoriosDto(Manana, 3, 2, 1, 0), resultado);
        Assert.Equal(2, notificador.Enviados.Count);
    }

    [Fact]
    public async Task Enviar_CuandoNoEsAdministrador_EntoncesLanzaAccesoDenegado()
    {
        var useCase = new EnviarRecordatoriosUseCase(new FakeTurnosARecordar(), new FakeNotificador(),
            FakeUsuarioActual.Secretaria(), new FakeReloj(new DateTime(2026, 11, 30, 18, 0, 0)));

        await Assert.ThrowsAsync<AccesoDenegadoException>(() => useCase.EjecutarAsync());
    }

    private sealed class FakeTurnosARecordar : IConsultaTurnosARecordar
    {
        public List<TurnoARecordar> Turnos { get; } = new();
        public DateOnly? FechaConsultada { get; private set; }

        public Task<IReadOnlyList<TurnoARecordar>> ListarAsync(DateOnly fecha, CancellationToken ct = default)
        {
            FechaConsultada = fecha;
            return Task.FromResult<IReadOnlyList<TurnoARecordar>>(Turnos);
        }
    }

    private sealed class FakeNotificador : INotificador
    {
        public List<MensajeNotificacion> Enviados { get; } = new();

        public Task<bool> EnviarAsync(MensajeNotificacion mensaje, CancellationToken ct = default)
        {
            Enviados.Add(mensaje);
            return Task.FromResult(true);
        }
    }
}
