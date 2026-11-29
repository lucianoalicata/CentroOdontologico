using Clinica.Dominio.Pagos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Pagos;

/// <summary>Columnas comunes a los ítems de presupuestos y de cargos.</summary>
internal static class LineaPrestacionConfig
{
    public static void Configurar<T>(EntityTypeBuilder<T> builder) where T : LineaPrestacion
    {
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Codigo).IsRequired().HasMaxLength(LineaPrestacion.LongitudMaximaCodigo);
        builder.Property(i => i.Titulo).IsRequired().HasMaxLength(LineaPrestacion.LongitudMaximaTitulo);
        builder.Property(i => i.PrecioUnitario).HasPrecision(18, 2);
        builder.Ignore(i => i.Subtotal);
    }
}
