using Clinica.Dominio.ObrasSociales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.ObrasSociales;

public class ObraSocialConfig : IEntityTypeConfiguration<ObraSocial>
{
    public void Configure(EntityTypeBuilder<ObraSocial> builder)
    {
        builder.ToTable("ObrasSociales");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.Codigo).IsRequired().HasMaxLength(ObraSocial.LongitudMaximaCodigo);
        builder.Property(o => o.Nombre).IsRequired().HasMaxLength(ObraSocial.LongitudMaximaNombre);
        builder.Property(o => o.Modalidad).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.PorcentajeCobertura).HasPrecision(5, 2);
        builder.Property(o => o.UrlPortal).HasMaxLength(ObraSocial.LongitudMaximaUrlPortal);

        // Único también entre las dadas de baja: un alta con el mismo código reactiva la existente.
        builder.HasIndex(o => o.Codigo).IsUnique();
    }
}
