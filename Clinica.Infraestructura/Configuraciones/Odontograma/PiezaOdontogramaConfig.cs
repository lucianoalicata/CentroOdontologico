using Clinica.Dominio.Odontograma;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Odontograma;

public class PiezaOdontogramaConfig : IEntityTypeConfiguration<PiezaOdontograma>
{
    public void Configure(EntityTypeBuilder<PiezaOdontograma> builder)
    {
        builder.ToTable("PiezasOdontograma");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.OdontogramaId).IsRequired();
        builder.Property(p => p.CodigoFdi).IsRequired();

        builder.HasMany(p => p.Estados)
            .WithOne()
            .HasForeignKey(e => e.PiezaOdontogramaId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Estados)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Se calcula a partir de Estados; no es otra relación.
        builder.Ignore(p => p.EstadosVigentes);

        builder.HasIndex(p => new { p.OdontogramaId, p.CodigoFdi }).IsUnique();
    }
}