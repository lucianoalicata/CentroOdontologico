using Clinica.Dominio.Odontograma;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Odontograma;

public class CondicionDentalConfig : IEntityTypeConfiguration<CondicionDental>
{
    public void Configure(EntityTypeBuilder<CondicionDental> builder)
    {
        builder.ToTable("CondicionesDentales");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Codigo)
            .IsRequired()
            .HasMaxLength(CondicionDental.LongitudMaximaCodigo);

        builder.Property(c => c.Nombre)
            .IsRequired()
            .HasMaxLength(CondicionDental.LongitudMaximaNombre);

        builder.Property(c => c.AplicaPorSuperficie).IsRequired();
        builder.Property(c => c.Activa).IsRequired();

        builder.HasIndex(c => c.Codigo).IsUnique();
    }
}