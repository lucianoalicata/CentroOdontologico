using Clinica.Dominio.Configuracion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Configuracion;

public class DatosClinicaConfig : IEntityTypeConfiguration<DatosClinica>
{
    public void Configure(EntityTypeBuilder<DatosClinica> builder)
    {
        builder.ToTable("DatosClinica");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Nombre).IsRequired().HasMaxLength(DatosClinica.LongitudMaximaNombre);
        builder.Property(d => d.Telefono).HasMaxLength(DatosClinica.LongitudMaximaTelefono);
        builder.Property(d => d.Direccion).HasMaxLength(DatosClinica.LongitudMaximaDireccion);
        builder.Property(d => d.Email).HasMaxLength(DatosClinica.LongitudMaximaEmail);
        builder.Property(d => d.Cuit).HasMaxLength(DatosClinica.LongitudCuit);
    }
}
