using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Pagos;

/// <summary>Cobro registrado contra un cargo. Es un dato financiero: nunca se modifica ni se borra.</summary>
public class Pago : Entidad
{
    public int CargoId { get; private set; }
    public decimal Monto { get; private set; }
    public MedioPago Medio { get; private set; }
    public DateTime Fecha { get; private set; }

    /// <summary>Usuario que registró el cobro.</summary>
    public int RegistradoPor { get; private set; }

    /// <summary>Si el cargo tiene cuotas, la primera que este pago empieza a cancelar.</summary>
    public int? NumeroCuota { get; private set; }

    protected Pago() { }

    internal Pago(decimal monto, MedioPago medio, DateTime fechaUtc, int registradoPor, int? numeroCuota)
    {
        Monto = monto;
        Medio = medio;
        Fecha = fechaUtc;
        RegistradoPor = registradoPor;
        NumeroCuota = numeroCuota;
    }
}
