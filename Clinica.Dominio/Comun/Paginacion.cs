namespace Clinica.Dominio.Comun;

/// <summary>
/// Límites de los listados paginados. El tope evita que un pedido con un pageSize enorme
/// traiga toda la tabla de una vez.
/// </summary>
public static class Paginacion
{
    public const int TamanoPorDefecto = 10;
    public const int TamanoMaximo = 50;

    /// <summary>Página mínima 1; tamaño por defecto si es inválido y nunca mayor que el máximo.</summary>
    public static (int PageIndex, int PageSize) Normalizar(int pageIndex, int pageSize) => (
        Math.Max(pageIndex, 1),
        pageSize < 1 ? TamanoPorDefecto : Math.Min(pageSize, TamanoMaximo));
}
