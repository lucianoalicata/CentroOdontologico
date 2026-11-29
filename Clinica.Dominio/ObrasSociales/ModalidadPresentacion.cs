namespace Clinica.Dominio.ObrasSociales;

/// <summary>Cómo presenta la clínica las prestaciones cubiertas para cobrarlas a la obra social.</summary>
public enum ModalidadPresentacion
{
    /// <summary>Sin plataforma (por ejemplo, Galeno): planilla en papel presentada en el Círculo Odontológico.</summary>
    PlanillaCirculo,

    /// <summary>Con plataforma (por ejemplo, OSDE o Sancor): carga manual de cada prestación en su portal.</summary>
    PortalWeb,
}
