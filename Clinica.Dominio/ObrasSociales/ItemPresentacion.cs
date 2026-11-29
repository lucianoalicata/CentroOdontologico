using Clinica.Dominio.Comun;

namespace Clinica.Dominio.ObrasSociales;

/// <summary>
/// Prestación cubierta incluida en una presentación: una línea de un cargo, con los datos que
/// pide la planilla (paciente, afiliado, fecha, código y pieza) copiados al armarla.
/// </summary>
public class ItemPresentacion : Entidad
{
    public const int LongitudMaximaNombre = 200;
    public const int LongitudMaximaCodigo = 20;
    public const int LongitudMaximaTitulo = 200;
    public const int LongitudMaximaAfiliado = 30;
    public const int LongitudMaximaAutorizacion = 50;
    public const int LongitudMaximaMotivo = 300;

    public int PresentacionId { get; private set; }

    /// <summary>Línea del cargo (módulo Pagos) que se presenta; única entre todas las presentaciones.</summary>
    public int ItemCargoId { get; private set; }
    public int CargoId { get; private set; }
    public int PacienteId { get; private set; }
    public string NombrePaciente { get; private set; } = null!;
    public string NumeroAfiliado { get; private set; } = null!;
    public DateOnly Fecha { get; private set; }
    public string Codigo { get; private set; } = null!;
    public string Titulo { get; private set; } = null!;
    public int Cantidad { get; private set; }
    public int? PiezaDental { get; private set; }

    /// <summary>Lo que se le cobra a la obra social por esta línea.</summary>
    public decimal Monto { get; private set; }

    public EstadoItemPresentacion Estado { get; private set; }
    public string? CodigoAutorizacion { get; private set; }
    public string? MotivoRechazo { get; private set; }

    public bool EstaResuelto => Estado is EstadoItemPresentacion.Aceptado or EstadoItemPresentacion.Rechazado;

    protected ItemPresentacion() { }

    public ItemPresentacion(
        int itemCargoId, int cargoId, int pacienteId, string nombrePaciente, string numeroAfiliado, DateOnly fecha,
        string codigo, string titulo, int cantidad, int? piezaDental, decimal monto)
    {
        ItemCargoId = Guard.IdValido(itemCargoId, "Línea del cargo");
        CargoId = Guard.IdValido(cargoId, "Cargo");
        PacienteId = Guard.IdValido(pacienteId, "Paciente");
        NombrePaciente = Guard.Texto(nombrePaciente, LongitudMaximaNombre, "Paciente");
        NumeroAfiliado = Guard.Texto(numeroAfiliado, LongitudMaximaAfiliado, "Número de afiliado");
        Fecha = fecha;
        Codigo = Guard.Texto(codigo, LongitudMaximaCodigo, "Código");
        Titulo = Guard.Texto(titulo, LongitudMaximaTitulo, "Título");
        Cantidad = cantidad;
        PiezaDental = piezaDental;
        Monto = Guard.NoNegativo(monto, "Monto");
        Estado = EstadoItemPresentacion.Pendiente;
    }

    internal void MarcarCargadoEnPortal(string codigoAutorizacion)
    {
        if (Estado != EstadoItemPresentacion.Pendiente)
            throw new DomainException("La prestación ya se cargó en el portal.");
        CodigoAutorizacion = Guard.Texto(codigoAutorizacion, LongitudMaximaAutorizacion, "Código de autorización");
        Estado = EstadoItemPresentacion.CargadoEnPortal;
    }

    internal void RegistrarResultado(bool aceptado, string? motivo)
    {
        if (EstaResuelto)
            throw new DomainException("El resultado de esta prestación ya fue registrado.");

        if (aceptado)
        {
            Estado = EstadoItemPresentacion.Aceptado;
            MotivoRechazo = null;
        }
        else
        {
            MotivoRechazo = Guard.Texto(motivo, LongitudMaximaMotivo, "Motivo del rechazo");
            Estado = EstadoItemPresentacion.Rechazado;
        }
    }
}
