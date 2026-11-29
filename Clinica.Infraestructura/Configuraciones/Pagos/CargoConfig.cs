using Clinica.Dominio.Identidad;
using Clinica.Dominio.ObrasSociales;
using Clinica.Dominio.Pagos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinica.Infraestructura.Configuraciones.Pagos;

public class CargoConfig : IEntityTypeConfiguration<Cargo>
{
    public void Configure(EntityTypeBuilder<Cargo> builder)
    {
        builder.ToTable("Cargos");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Concepto).IsRequired().HasMaxLength(Cargo.LongitudMaximaConcepto);
        builder.Property(c => c.Origen).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.NumeroAfiliado).HasMaxLength(CoberturaCargo.LongitudMaximaNumeroAfiliado);
        builder.Property(c => c.PorcentajeCobertura).HasPrecision(5, 2);
        builder.Property(c => c.Total).HasPrecision(18, 2);
        builder.Property(c => c.MontoObraSocial).HasPrecision(18, 2);
        builder.Property(c => c.MontoPaciente).HasPrecision(18, 2);
        builder.Property(c => c.MotivoAnulacion).HasMaxLength(Cargo.LongitudMaximaMotivoAnulacion);

        builder.Ignore(c => c.TieneCobertura);
        builder.Ignore(c => c.Pagado);
        builder.Ignore(c => c.Saldo);
        builder.Ignore(c => c.EstaSaldado);

        builder.HasOne<PacientePerfil>().WithMany().HasForeignKey(c => c.PacienteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ObraSocial>().WithMany().HasForeignKey(c => c.ObraSocialId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Presupuesto>().WithMany().HasForeignKey(c => c.PresupuestoId).OnDelete(DeleteBehavior.Restrict);

        // Turno y entrada de historia clínica son de otros módulos: solo Id e índice, sin FK.
        builder.HasIndex(c => c.TurnoId);
        builder.HasIndex(c => c.EntradaHistoriaClinicaId);
        // Para armar las presentaciones del período.
        builder.HasIndex(c => new { c.ObraSocialId, c.Fecha });

        builder.HasMany(c => c.Items).WithOne().HasForeignKey(i => i.CargoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(c => c.Cuotas).WithOne().HasForeignKey(q => q.CargoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(c => c.Pagos).WithOne().HasForeignKey(p => p.CargoId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(c => c.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(c => c.Cuotas).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(c => c.Pagos).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class ItemCargoConfig : IEntityTypeConfiguration<ItemCargo>
{
    public void Configure(EntityTypeBuilder<ItemCargo> builder)
    {
        builder.ToTable("ItemsCargo");
        LineaPrestacionConfig.Configurar(builder);
    }
}

public class CuotaConfig : IEntityTypeConfiguration<Cuota>
{
    public void Configure(EntityTypeBuilder<Cuota> builder)
    {
        builder.ToTable("Cuotas");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Monto).HasPrecision(18, 2);
        builder.HasIndex(q => new { q.CargoId, q.Numero }).IsUnique();
    }
}

public class PagoConfig : IEntityTypeConfiguration<Pago>
{
    public void Configure(EntityTypeBuilder<Pago> builder)
    {
        builder.ToTable("Pagos");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Monto).HasPrecision(18, 2);
        builder.Property(p => p.Medio).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(p => p.RegistradoPor).OnDelete(DeleteBehavior.Restrict);
    }
}
