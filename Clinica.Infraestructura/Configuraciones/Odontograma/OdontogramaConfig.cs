using Clinica.Dominio.Identidad;
using Clinica.Dominio.Odontograma;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Odontograma;

public class OdontogramaConfig : IEntityTypeConfiguration<Dominio.Odontograma.Odontograma>
{
    public void Configure(EntityTypeBuilder<Dominio.Odontograma.Odontograma> builder)
    {
        builder.ToTable("Odontogramas");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.PacienteId).IsRequired();
        builder.Property(o => o.Tipo)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(o => o.EstaCerrado).IsRequired();
        builder.Property(o => o.FechaCierre);
        builder.Property(o => o.CerradoPor);

        builder.HasMany(o => o.Piezas)
            .WithOne()
            .HasForeignKey(p => p.OdontogramaId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.Piezas)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<PacientePerfil>()
            .WithMany()
            .HasForeignKey(o => o.PacienteId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => new { o.PacienteId, o.Tipo });
    }
}