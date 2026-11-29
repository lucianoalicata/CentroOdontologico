using Clinica.Dominio.Comun;

namespace Clinica.Dominio.ObrasSociales;

/// <summary>
/// Obra social con la que trabaja la clínica. El porcentaje de cobertura es general:
/// la parte cubierta se cobra a la obra social y el resto, al paciente.
/// </summary>
public class ObraSocial : EntidadConBorradoLogico
{
    public const int LongitudMaximaCodigo = 20;
    public const int LongitudMaximaNombre = 100;
    public const int LongitudMaximaUrlPortal = 200;

    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;
    public ModalidadPresentacion Modalidad { get; private set; }
    public decimal PorcentajeCobertura { get; private set; }
    public string? UrlPortal { get; private set; }

    protected ObraSocial() { }

    public ObraSocial(
        string codigo, string nombre, ModalidadPresentacion modalidad, decimal porcentajeCobertura, string? urlPortal = null)
    {
        Codigo = Guard.Texto(codigo, LongitudMaximaCodigo, "Código").ToUpperInvariant();
        Actualizar(nombre, modalidad, porcentajeCobertura, urlPortal);
    }

    /// <summary>Modifica los datos editables. El código identifica a la obra social y no cambia.</summary>
    public void Actualizar(string nombre, ModalidadPresentacion modalidad, decimal porcentajeCobertura, string? urlPortal)
    {
        if (!Enum.IsDefined(modalidad))
            throw new DomainException("La modalidad de presentación no es válida.");
        if (porcentajeCobertura is < 0 or > 100)
            throw new DomainException("El porcentaje de cobertura debe estar entre 0 y 100.");

        Nombre = Guard.Texto(nombre, LongitudMaximaNombre, "Nombre");
        Modalidad = modalidad;
        PorcentajeCobertura = porcentajeCobertura;
        UrlPortal = string.IsNullOrWhiteSpace(urlPortal)
            ? null
            : Guard.LargoMaximo(urlPortal.Trim(), LongitudMaximaUrlPortal, "URL del portal");
    }

    /// <summary>Parte de un importe que cubre la obra social, redondeada a centavos.</summary>
    public decimal CalcularMontoCubierto(decimal importe) => Cobertura.MontoCubierto(importe, PorcentajeCobertura);
}
