using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Odontograma;

/// <summary>
/// Superficies que tiene cada pieza según su posición en la boca (notación FDI):
/// - Todas tienen vestibular, mesial y distal.
/// - La cara interna es palatina en el maxilar superior (cuadrantes 1, 2, 5 y 6) y lingual
///   en el inferior (3, 4, 7 y 8).
/// - La cara de trabajo es incisal en las piezas anteriores (incisivos y caninos) y oclusal
///   en las posteriores (premolares y molares).
/// </summary>
public static class AnatomiaDental
{
    public static bool EsSuperior(int codigoFdi) =>
        NotacionFdi.Validar(codigoFdi) / 10 is 1 or 2 or 5 or 6;

    /// <summary>Incisivos centrales, laterales y caninos (posiciones 1 a 3 de cada cuadrante).</summary>
    public static bool EsAnterior(int codigoFdi) =>
        NotacionFdi.Validar(codigoFdi) % 10 is >= 1 and <= 3;

    public static IReadOnlyList<SuperficieDental> SuperficiesDe(int codigoFdi) =>
    [
        SuperficieDental.Vestibular,
        EsSuperior(codigoFdi) ? SuperficieDental.Palatina : SuperficieDental.Lingual,
        SuperficieDental.Mesial,
        SuperficieDental.Distal,
        EsAnterior(codigoFdi) ? SuperficieDental.Incisal : SuperficieDental.Oclusal,
    ];

    /// <summary>Verifica que la superficie exista en la pieza (por ejemplo, un incisivo no tiene cara oclusal).</summary>
    public static SuperficieDental? ValidarSuperficie(int codigoFdi, SuperficieDental? superficie)
    {
        if (!superficie.HasValue)
            return null;

        if (!Enum.IsDefined(superficie.Value))
            throw new DomainException("La superficie dental no es válida.");

        var validas = SuperficiesDe(codigoFdi);
        if (!validas.Contains(superficie.Value))
            throw new DomainException(
                $"La pieza {codigoFdi} no tiene superficie {Nombre(superficie.Value)}. " +
                $"Sus superficies son: {string.Join(", ", validas.Select(Nombre))}.");

        return superficie;
    }

    private static string Nombre(SuperficieDental superficie) => superficie.ToString().ToLowerInvariant();
}
