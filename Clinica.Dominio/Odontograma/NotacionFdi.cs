using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Odontograma;

/// <summary>
/// Validación y normalización de piezas dentales en notación ISO/FDI:
/// - Permanente: cuadrantes 1..4, dientes 1..8 (11-18, 21-28, 31-38, 41-48)
/// - Temporal: cuadrantes 5..8, dientes 1..5 (51-55, 61-65, 71-75, 81-85)
/// </summary>
public static class NotacionFdi
{
    public static bool EsValida(int codigoFdi)
    {
        var cuadrante = codigoFdi / 10;
        var diente = codigoFdi % 10;

        return cuadrante switch
        {
            >= 1 and <= 4 => diente is >= 1 and <= 8,
            >= 5 and <= 8 => diente is >= 1 and <= 5,
            _ => false
        };
    }

    public static bool EsTemporal(int codigoFdi) =>
        EsValida(codigoFdi) && (codigoFdi / 10) is >= 5 and <= 8;

    public static bool EsPermanente(int codigoFdi) =>
        EsValida(codigoFdi) && (codigoFdi / 10) is >= 1 and <= 4;

    public static int Validar(int codigoFdi)
    {
        if (!EsValida(codigoFdi))
            throw new DomainException($"La pieza dental '{codigoFdi}' no es válida en notación FDI.");

        return codigoFdi;
    }
}