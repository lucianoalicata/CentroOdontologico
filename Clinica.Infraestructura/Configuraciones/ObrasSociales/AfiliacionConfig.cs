using Clinica.Dominio.Identidad;
using Clinica.Dominio.ObrasSociales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.ObrasSociales;

public class AfiliacionConfig : IEntityTypeConfiguration<Afiliacion>
{
    public void Configure(EntityTypeBuilder<Afiliacion> builder)
    {
        builder.ToTable("Afiliaciones");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.NumeroAfiliado).IsRequired().HasMaxLength(Afiliacion.LongitudMaximaNumero);
        builder.Property(a => a.Plan).HasMaxLength(Afiliacion.LongitudMaximaPlan);
        builder.Property(a => a.EstadoVerificacion).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.DetalleVerificacion).HasMaxLength(Afiliacion.LongitudMaximaDetalle);

        builder.HasOne<PacientePerfil>()
            .WithMany()
            .HasForeignKey(a => a.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ObraSocial>()
            .WithMany()
            .HasForeignKey(a => a.ObraSocialId)
            .OnDelete(DeleteBehavior.Restrict);

        // Una afiliación por paciente y obra social (la baja y el regreso reutilizan la misma fila).
        builder.HasIndex(a => new { a.PacienteId, a.ObraSocialId }).IsUnique();
    }
}
