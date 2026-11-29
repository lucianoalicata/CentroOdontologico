using Clinica.Dominio.Comun;

namespace Clinica.Dominio.Pagos;

/// <summary>
/// Cobertura vigente al generar el cargo: se copia (obra social, afiliado y porcentaje)
/// para que un cambio posterior en la obra social no altere lo ya facturado.
/// </summary>
public sealed record CoberturaCargo
{
    public const int LongitudMaximaNumeroAfiliado = 30;

    public int ObraSocialId { get; }
    public string NumeroAfiliado { get; }
    public decimal Porcentaje { get; }

    public CoberturaCargo(int obraSocialId, string numeroAfiliado, decimal porcentaje)
    {
        ObraSocialId = Guard.IdValido(obraSocialId, "Obra social");
        NumeroAfiliado = Guard.Texto(numeroAfiliado, LongitudMaximaNumeroAfiliado, "Número de afiliado");
        if (porcentaje is < 0 or > 100)
            throw new DomainException("El porcentaje de cobertura debe estar entre 0 y 100.");
        Porcentaje = porcentaje;
    }
}
