using Clinica.Aplicacion.Comun.Excepciones;
using Clinica.Aplicacion.Notificaciones.Puertos;
using Clinica.Aplicacion.Notificaciones.Servicios;
using Clinica.Dominio.Configuracion;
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
        var clinica = new FakeDatosClinica { Datos = new DatosClinica("Clínica Sonrisa", "381 444-5555", null, null, null) };
        var useCase = new EnviarRecordatoriosUseCase(consulta, notificador, FakeUsuarioActual.Administrador(),
            new FakeReloj(new DateTime(2026, 11, 30, 18, 0, 0)), clinica);

        var resultado = await useCase.EjecutarAsync();

        Assert.Equal(Manana, consulta.FechaConsultada);
        Assert.Equal(new ResultadoRecordatoriosDto(Manana, 3, 2, 1, 0), resultado);
        Assert.Equal(2, notificador.Enviados.Count);
        Assert.Contains("Clínica Sonrisa", notificador.Enviados[0].Texto);
        Assert.Contains("381 444-5555", notificador.Enviados[0].Texto);
    }

    [Fact]
    public void Armar_CuandoNoHayDatosDeLaClinica_EntoncesUsaElNombrePredeterminado()
    {
        var mensaje = PlantillaRecordatorio.Armar(Turno(1));

        Assert.Contains(DatosClinica.NombrePredeterminado, mensaje.Texto);
        Assert.Contains("llamando a la clínica", mensaje.Texto);
    }

    [Fact]
    public async Task Enviar_CuandoNoEsAdministrador_EntoncesLanzaAccesoDenegado()
    {
        var useCase = new EnviarRecordatoriosUseCase(new FakeTurnosARecordar(), new FakeNotificador(),
            FakeUsuarioActual.Secretaria(), new FakeReloj(new DateTime(2026, 11, 30, 18, 0, 0)), new FakeDatosClinica());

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

    private sealed class FakeDatosClinica : IDatosClinicaRepository
    {
        public DatosClinica? Datos { get; set; }

        public Task<DatosClinica?> ObtenerAsync(CancellationToken ct = default) => Task.FromResult(Datos);

        public Task AgregarAsync(DatosClinica datos, CancellationToken ct = default)
        {
            Datos = datos;
            return Task.CompletedTask;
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
