namespace Clinica.Dominio.Identidad;

/// <summary>
/// Interpreta el texto del buscador de pacientes:
/// - Las palabras deben aparecer en el nombre o en el apellido, en cualquier orden
///   ("Pérez Juan" y "Juan Pérez" encuentran al mismo paciente).
/// - Los números (sin puntos, guiones ni espacios) se buscan en el DNI o en el teléfono.
/// Si hay ambos, el paciente debe cumplir las dos condiciones.
/// </summary>
public sealed class CriterioBusquedaPaciente
{
    /// <summary>Tope de palabras para no armar consultas enormes con un filtro muy largo.</summary>
    public const int MaximoPalabras = 5;

    public IReadOnlyList<string> Palabras { get; }
    public string? Digitos { get; }
    public bool EstaVacio => Palabras.Count == 0 && Digitos is null;

    private CriterioBusquedaPaciente(IReadOnlyList<string> palabras, string? digitos)
    {
        Palabras = palabras;
        Digitos = digitos;
    }

    public static CriterioBusquedaPaciente Crear(string? filtro)
    {
        var partes = (filtro ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // Un token es numérico si, sin separadores, solo tiene dígitos (DNI "30.111.222", teléfono "555-4444").
        var numericas = partes.Where(EsNumerico).ToList();
        var palabras = partes
            .Except(numericas)
            .Select(p => p.ToLowerInvariant())
            .Distinct()
            .Take(MaximoPalabras)
            .ToList();

        var digitos = string.Concat(numericas.SelectMany(p => p.Where(char.IsDigit)));
        return new CriterioBusquedaPaciente(palabras, digitos.Length == 0 ? null : digitos);
    }

    private static bool EsNumerico(string token)
    {
        var sinSeparadores = token.Replace(".", "").Replace("-", "");
        return sinSeparadores.Length > 0 && sinSeparadores.All(char.IsDigit);
    }
}
