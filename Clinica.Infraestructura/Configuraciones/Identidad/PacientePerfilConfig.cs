using Clinica.Dominio.Identidad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Identidad;

public class PacientePerfilConfig : IEntityTypeConfiguration<PacientePerfil>
{
    public void Configure(EntityTypeBuilder<PacientePerfil> builder)
    {
        builder.ToTable("Pacientes");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Nombre).IsRequired().HasMaxLength(PacientePerfil.LongitudMaximaNombre);
        builder.Property(p => p.Apellido).IsRequired().HasMaxLength(PacientePerfil.LongitudMaximaApellido);
        builder.Property(p => p.Dni).IsRequired().HasMaxLength(PacientePerfil.LongitudMaximaDni);
        builder.Property(p => p.Domicilio).HasMaxLength(PacientePerfil.LongitudMaximaDomicilio);
        builder.Property(p => p.Telefono).IsRequired().HasMaxLength(PacientePerfil.LongitudMaximaTelefono);

        builder.HasIndex(p => p.Dni).IsUnique();

        // 1 a 0..1 opcional con Usuario
        builder.HasOne<Usuario>()
            .WithOne()
            .HasForeignKey<PacientePerfil>(p => p.UsuarioId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}