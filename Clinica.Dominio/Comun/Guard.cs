namespace Clinica.Dominio.Comun;

public static class Guard
{
    public static string NoVacio(string? valor, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new DomainException($"{campo} es obligatorio.");
        return valor.Trim();
    }

    /// <summary>
    /// Rechaza textos más largos que la columna donde se guardan, para que el error llegue
    /// como DomainException (400) y no como una excepción de la base de datos (500).
    /// </summary>
    public static string LargoMaximo(string valor, int maximo, string campo)
    {
        if (valor.Length > maximo)
            throw new DomainException($"{campo} no puede superar los {maximo} caracteres.");
        return valor;
    }

    /// <summary>Texto obligatorio, sin espacios sobrantes y con largo máximo.</summary>
    public static string Texto(string? valor, int maximo, string campo) =>
        LargoMaximo(NoVacio(valor, campo), maximo, campo);

    public static int IdValido(int valor, string campo)
    {
        if (valor <= 0)
            throw new DomainException($"{campo} no es válido.");
        return valor;
    }

    public static decimal NoNegativo(decimal valor, string campo)
    {
        if (valor < 0)
            throw new DomainException($"{campo} no puede ser negativo.");
        return valor;
    }
}