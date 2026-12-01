namespace Clinica.Dominio.Configuracion;

public interface IDatosClinicaRepository
{
    /// <summary>El registro de datos de la clínica, o null si todavía no se cargó.</summary>
    Task<DatosClinica?> ObtenerAsync(CancellationToken ct = default);

    Task AgregarAsync(DatosClinica datos, CancellationToken ct = default);
}
