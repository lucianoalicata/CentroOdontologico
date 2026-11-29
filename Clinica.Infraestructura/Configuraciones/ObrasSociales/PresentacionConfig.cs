using Clinica.Dominio.Identidad;
using Clinica.Dominio.ObrasSociales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.ObrasSociales;

public class PresentacionConfig : IEntityTypeConfiguration<Presentacion>
{
    public void Configure(EntityTypeBuilder<Presentacion> builder)
    {
        builder.ToTable("Presentaciones");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Modalidad).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Estado).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Ignore(p => p.TotalPresentado);
        builder.Ignore(p => p.TotalAceptado);
        builder.Ignore(p => p.TotalRechazado);

        builder.HasOne<ObraSocial>().WithMany().HasForeignKey(p => p.ObraSocialId).OnDelete(DeleteBehavior.Restrict);

        // Una presentación por obra social y mes.
        builder.HasIndex(p => new { p.ObraSocialId, p.Anio, p.Mes }).IsUnique();

        builder.HasMany(p => p.Items).WithOne().HasForeignKey(i => i.PresentacionId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(p => p.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class ItemPresentacionConfig : IEntityTypeConfiguration<ItemPresentacion>
{
    public void Configure(EntityTypeBuilder<ItemPresentacion> builder)
    {
        builder.ToTable("ItemsPresentacion");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.NombrePaciente).IsRequired().HasMaxLength(ItemPresentacion.LongitudMaximaNombre);
        builder.Property(i => i.NumeroAfiliado).IsRequired().HasMaxLength(ItemPresentacion.LongitudMaximaAfiliado);
        builder.Property(i => i.Codigo).IsRequired().HasMaxLength(ItemPresentacion.LongitudMaximaCodigo);
        builder.Property(i => i.Titulo).IsRequired().HasMaxLength(ItemPresentacion.LongitudMaximaTitulo);
        builder.Property(i => i.Monto).HasPrecision(18, 2);
        builder.Property(i => i.Estado).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.CodigoAutorizacion).HasMaxLength(ItemPresentacion.LongitudMaximaAutorizacion);
        builder.Property(i => i.MotivoRechazo).HasMaxLength(ItemPresentacion.LongitudMaximaMotivo);
        builder.Ignore(i => i.EstaResuelto);

        builder.HasOne<PacientePerfil>().WithMany().HasForeignKey(i => i.PacienteId).OnDelete(DeleteBehavior.Restrict);

        // La línea del cargo es de otro módulo (Pagos): solo Id, única para no presentarla dos veces.
        builder.HasIndex(i => i.ItemCargoId).IsUnique();
        builder.HasIndex(i => i.CargoId);
    }
}
