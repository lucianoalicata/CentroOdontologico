namespace Clinica.Dominio.ObrasSociales;

/// <summary>Cálculo de la parte cubierta por la obra social, compartido con la cuenta corriente.</summary>
public static class Cobertura
{
    public static decimal MontoCubierto(decimal importe, decimal porcentaje) =>
        Math.Round(importe * porcentaje / 100m, 2, MidpointRounding.AwayFromZero);
}
