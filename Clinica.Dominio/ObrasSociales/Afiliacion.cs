using Clinica.Dominio.Comun;

namespace Clinica.Dominio.ObrasSociales;

/// <summary>
/// Pertenencia de un paciente a una obra social. Solo una afiliación verificada como activa
/// se usa para facturar; la verificación la informa la obra social (hoy, simulada).
/// </summary>
public class Afiliacion : EntidadConBorradoLogico
{
    public const int LongitudMaximaNumero = 30;
    public const int LongitudMaximaPlan = 60;
    public const int LongitudMaximaDetalle = 200;

    /// <summary>Referencia a PacientePerfil.Id (otro módulo, solo por Id).</summary>
    public int PacienteId { get; private set; }
    public int ObraSocialId { get; private set; }
    public string NumeroAfiliado { get; private set; } = null!;
    public string? Plan { get; private set; }
    public EstadoVerificacion EstadoVerificacion { get; private set; }
    public DateTime? FechaVerificacion { get; private set; }
    public string? DetalleVerificacion { get; private set; }

    public bool PuedeFacturarse => Activo && EstadoVerificacion == EstadoVerificacion.Activa;

    protected Afiliacion() { }

    public Afiliacion(int pacienteId, int obraSocialId, string numeroAfiliado, string? plan)
    {
        PacienteId = Guard.IdValido(pacienteId, "Paciente");
        ObraSocialId = Guard.IdValido(obraSocialId, "Obra social");
        NumeroAfiliado = NormalizarNumero(numeroAfiliado);
        Plan = NormalizarPlan(plan);
        EstadoVerificacion = EstadoVerificacion.SinVerificar;
    }

    /// <summary>Si cambia el número, la verificación anterior deja de valer.</summary>
    public void Actualizar(string numeroAfiliado, string? plan)
    {
        var numero = NormalizarNumero(numeroAfiliado);
        var planNormalizado = NormalizarPlan(plan);

        if (numero != NumeroAfiliado)
        {
            EstadoVerificacion = EstadoVerificacion.SinVerificar;
            FechaVerificacion = null;
            DetalleVerificacion = null;
        }

        NumeroAfiliado = numero;
        Plan = planNormalizado;
    }

    /// <summary>
    /// Vuelve a dar de alta una afiliación dada de baja. La verificación anterior no vale
    /// (pudo cambiar su situación mientras estuvo de baja), aunque el número sea el mismo.
    /// </summary>
    public void Reincorporar(string numeroAfiliado, string? plan)
    {
        var numero = NormalizarNumero(numeroAfiliado);
        var planNormalizado = NormalizarPlan(plan);

        NumeroAfiliado = numero;
        Plan = planNormalizado;
        EstadoVerificacion = EstadoVerificacion.SinVerificar;
        FechaVerificacion = null;
        DetalleVerificacion = null;
        Reactivar();
    }

    public void RegistrarVerificacion(EstadoVerificacion resultado, DateTime fechaUtc, string? detalle)
    {
        if (resultado == EstadoVerificacion.SinVerificar || !Enum.IsDefined(resultado))
            throw new DomainException("El resultado de la verificación no es válido.");

        EstadoVerificacion = resultado;
        FechaVerificacion = fechaUtc;
        DetalleVerificacion = string.IsNullOrWhiteSpace(detalle)
            ? null
            : Guard.LargoMaximo(detalle.Trim(), LongitudMaximaDetalle, "Detalle de la verificación");
    }

    private static string NormalizarNumero(string numero) =>
        Guard.Texto(numero, LongitudMaximaNumero, "Número de afiliado");

    private static string? NormalizarPlan(string? plan) =>
        string.IsNullOrWhiteSpace(plan) ? null : Guard.LargoMaximo(plan.Trim(), LongitudMaximaPlan, "Plan");
}
