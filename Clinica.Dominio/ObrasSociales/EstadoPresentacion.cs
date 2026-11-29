namespace Clinica.Dominio.ObrasSociales;

public enum EstadoPresentacion
{
    /// <summary>Se están reuniendo (y, en el portal, cargando) las prestaciones del período.</summary>
    Abierta,

    /// <summary>Entregada en el Círculo o enviada desde el portal; se espera el resultado.</summary>
    Presentada,

    /// <summary>La obra social informó el resultado de todos los ítems.</summary>
    Cerrada,
}
