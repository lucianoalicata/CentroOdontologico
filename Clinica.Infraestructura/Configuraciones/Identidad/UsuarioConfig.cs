using Clinica.Dominio.Identidad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Identidad;

public class UsuarioConfig : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Nombre).IsRequired().HasMaxLength(Usuario.LongitudMaximaNombre);
        builder.Property(u => u.Apellido).IsRequired().HasMaxLength(Usuario.LongitudMaximaApellido);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(Usuario.LongitudMaximaEmail);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(Usuario.LongitudMaximaPasswordHash);

        builder.HasIndex(u => u.Email).IsUnique();

        // Mapeo del backing field para la colección inmutable
        builder.Navigation(u => u.Roles)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}