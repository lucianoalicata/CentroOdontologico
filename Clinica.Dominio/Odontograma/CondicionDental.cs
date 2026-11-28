using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Odontograma;

/// <summary>
/// Condición clínica o hallazgo odontológico registrable sobre una pieza o superficie.
/// </summary>
public class CondicionDental : Entidad
{
    public const int LongitudMaximaCodigo = 30;
    public const int LongitudMaximaNombre = 120;

    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;
    public bool AplicaPorSuperficie { get; private set; }
    public bool Activa { get; private set; }

    protected CondicionDental() { }

    public CondicionDental(string codigo, string nombre, bool aplicaPorSuperficie = true, bool activa = true)
    {
        Codigo = NormalizarTexto(codigo, LongitudMaximaCodigo, "El código de la condición");
        Nombre = NormalizarTexto(nombre, LongitudMaximaNombre, "El nombre de la condición");
        AplicaPorSuperficie = aplicaPorSuperficie;
        Activa = activa;
    }

    public void Actualizar(string codigo, string nombre, bool aplicaPorSuperficie, bool activa)
    {
        Codigo = NormalizarTexto(codigo, LongitudMaximaCodigo, "El código de la condición");
        Nombre = NormalizarTexto(nombre, LongitudMaximaNombre, "El nombre de la condición");
        AplicaPorSuperficie = aplicaPorSuperficie;
        Activa = activa;
    }

    private static string NormalizarTexto(string? valor, int longitudMaxima, string campo)
    {
        var limpio = Guard.NoVacio(valor, campo);
        if (limpio.Length > longitudMaxima)
            throw new DomainException($"{campo} no puede superar los {longitudMaxima} caracteres.");

        return limpio;
    }
}