using System.Linq.Expressions;
using Clinica.Dominio.Comun;
using Clinica.Dominio.Configuracion;
using Clinica.Dominio.HistoriaClinica;
using Clinica.Dominio.Identidad;
using Clinica.Dominio.Turnos;
using Clinica.Dominio.Odontograma;
using Clinica.Dominio.ObrasSociales;
using Clinica.Dominio.Pagos;
using OdontogramaEntidad = Clinica.Dominio.Odontograma.Odontograma;
using Microsoft.EntityFrameworkCore;

namespace Clinica.Infraestructura.Persistencia;

public class ClinicaDbContext : DbContext, IUnitOfWork
{
    public ClinicaDbContext(DbContextOptions<ClinicaDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioRol> UsuarioRoles => Set<UsuarioRol>();
    public DbSet<PacientePerfil> Pacientes => Set<PacientePerfil>();
    public DbSet<OdontologoPerfil> Odontologos => Set<OdontologoPerfil>();
    public DbSet<SecretariaPerfil> Secretarias => Set<SecretariaPerfil>();
    public DbSet<Prestacion> Prestaciones => Set<Prestacion>();
    public DbSet<Turno> Turnos => Set<Turno>();
    public DbSet<HorarioDisponible> HorariosDisponibles => Set<HorarioDisponible>();
    public DbSet<HistoriaClinicaPaciente> HistoriasClinicas => Set<HistoriaClinicaPaciente>();
    public DbSet<EntradaHistoriaClinica> EntradasHistoriaClinica => Set<EntradaHistoriaClinica>();
    public DbSet<PrestacionRealizada> PrestacionesRealizadas => Set<PrestacionRealizada>();
    public DbSet<ArchivoAdjunto> ArchivosAdjuntos => Set<ArchivoAdjunto>();
    public DbSet<CondicionDental> CondicionesDentales => Set<CondicionDental>();
    public DbSet<OdontogramaEntidad> Odontogramas => Set<OdontogramaEntidad>();
    public DbSet<PiezaOdontograma> PiezasOdontograma => Set<PiezaOdontograma>();
    public DbSet<EstadoPieza> EstadosPieza => Set<EstadoPieza>();
    public DbSet<ObraSocial> ObrasSociales => Set<ObraSocial>();
    public DbSet<Afiliacion> Afiliaciones => Set<Afiliacion>();
    public DbSet<Presentacion> Presentaciones => Set<Presentacion>();
    public DbSet<ItemPresentacion> ItemsPresentacion => Set<ItemPresentacion>();
    public DbSet<Presupuesto> Presupuestos => Set<Presupuesto>();
    public DbSet<ItemPresupuesto> ItemsPresupuesto => Set<ItemPresupuesto>();
    public DbSet<Cargo> Cargos => Set<Cargo>();
    public DbSet<ItemCargo> ItemsCargo => Set<ItemCargo>();
    public DbSet<Cuota> Cuotas => Set<Cuota>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<DatosClinica> DatosClinica => Set<DatosClinica>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplica todas las clases IEntityTypeConfiguration del proyecto
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicaDbContext).Assembly);

        // Global Query Filter para Soft Delete (IBorradoLogico)
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IBorradoLogico).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, nameof(IBorradoLogico.Activo));
                var filter = Expression.Lambda(Expression.Equal(property, Expression.Constant(true)), parameter);

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
            }
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<string>().HaveMaxLength(200);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<DateOnly>().HaveColumnType("date");
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var ahoraUtc = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<Entidad>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(Entidad.FechaCreacion)).CurrentValue = ahoraUtc;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(Entidad.FechaModificacion)).CurrentValue = ahoraUtc;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    public Task<int> GuardarCambiosAsync(CancellationToken ct = default)
    => SaveChangesAsync(ct);
}