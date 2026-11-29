using Clinica.Dominio.Identidad;
using Clinica.Dominio.Pagos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Pagos;

public class PresupuestoConfig : IEntityTypeConfiguration<Presupuesto>
{
    public void Configure(EntityTypeBuilder<Presupuesto> builder)
    {
        builder.ToTable("Presupuestos");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Observaciones).HasMaxLength(Presupuesto.LongitudMaximaObservaciones);
        builder.Property(p => p.Estado).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Ignore(p => p.Total);

        builder.HasOne<PacientePerfil>().WithMany().HasForeignKey(p => p.PacienteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OdontologoPerfil>().WithMany().HasForeignKey(p => p.OdontologoId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Items).WithOne().HasForeignKey(i => i.PresupuestoId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class ItemPresupuestoConfig : IEntityTypeConfiguration<ItemPresupuesto>
{
    public void Configure(EntityTypeBuilder<ItemPresupuesto> builder)
    {
        builder.ToTable("ItemsPresupuesto");
        LineaPrestacionConfig.Configurar(builder);
    }
}
