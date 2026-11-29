namespace Clinica.Dominio.Comun;

/// <summary>Cálculos de importes compartidos por los módulos (siempre en decimal y a centavos).</summary>
public static class Dinero
{
    /// <summary>Porcentaje de un importe, redondeado a centavos (el medio centavo se redondea hacia arriba).</summary>
    public static decimal Porcentaje(decimal importe, decimal porcentaje) =>
        Math.Round(importe * porcentaje / 100m, 2, MidpointRounding.AwayFromZero);
}
