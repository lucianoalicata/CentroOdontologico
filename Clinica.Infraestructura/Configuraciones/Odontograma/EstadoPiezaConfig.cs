using Clinica.Dominio.Odontograma;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Odontograma;

public class EstadoPiezaConfig : IEntityTypeConfiguration<EstadoPieza>
{
    public void Configure(EntityTypeBuilder<EstadoPieza> builder)
    {
        builder.ToTable("EstadosPieza");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.PiezaOdontogramaId).IsRequired();
        builder.Property(e => e.CondicionDentalId).IsRequired();
        builder.Property(e => e.CondicionCodigo)
            .IsRequired()
            .HasMaxLength(CondicionDental.LongitudMaximaCodigo);

        builder.Property(e => e.CondicionNombre)
            .IsRequired()
            .HasMaxLength(CondicionDental.LongitudMaximaNombre);

        builder.Property(e => e.Superficie)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(e => e.Etapa)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(e => e.Observaciones)
            .HasMaxLength(EstadoPieza.LongitudMaximaObservaciones);

        builder.Property(e => e.EntradaHistoriaClinicaId);

        builder.HasOne<CondicionDental>()
            .WithMany()
            .HasForeignKey(e => e.CondicionDentalId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.PiezaOdontogramaId, e.CondicionDentalId, e.Superficie });
    }
}