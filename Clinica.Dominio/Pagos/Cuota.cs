using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Pagos;

/// <summary>Vencimiento del plan de pagos de un cargo. Lo pagado se calcula desde los pagos del cargo.</summary>
public class Cuota : Entidad
{
    public int CargoId { get; private set; }
    public int Numero { get; private set; }
    public decimal Monto { get; private set; }
    public DateOnly Vencimiento { get; private set; }

    protected Cuota() { }

    internal Cuota(int numero, decimal monto, DateOnly vencimiento)
    {
        Numero = numero;
        Monto = monto;
        Vencimiento = vencimiento;
    }
}
