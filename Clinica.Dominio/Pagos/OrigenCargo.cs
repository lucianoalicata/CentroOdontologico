namespace Clinica.Dominio.Pagos;

public enum OrigenCargo
{
    /// <summary>Prestaciones realizadas en una atención (una entrada de historia clínica).</summary>
    Atencion,

    /// <summary>Presupuesto aceptado por el paciente.</summary>
    Presupuesto,

    /// <summary>Carga manual de la secretaría.</summary>
    Manual,
}
