using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using UCB_Hold.Server.Modules.Auditoria.Domain;
using UCB_Hold.Server.Modules.Configuracion.Domain;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Modules.Notificaciones.Domain;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence.RowLevelSecurity;

namespace UCB_Hold.Server.Shared.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Carrera> Carreras => Set<Carrera>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<GrupoEquipo> GruposEquipos => Set<GrupoEquipo>();
    public DbSet<Mueble> Muebles => Set<Mueble>();
    public DbSet<Gavetero> Gaveteros => Set<Gavetero>();
    public DbSet<Equipo> Equipos => Set<Equipo>();
    public DbSet<Ambiente> Ambientes => Set<Ambiente>();
    public DbSet<Procedencia> Procedencias => Set<Procedencia>();
    public DbSet<Accesorio> Accesorios => Set<Accesorio>();
    public DbSet<Componente> Componentes => Set<Componente>();
    public DbSet<EmpresaMantenimiento> EmpresasMantenimiento => Set<EmpresaMantenimiento>();
    public DbSet<Mantenimiento> Mantenimientos => Set<Mantenimiento>();
    public DbSet<DetalleMantenimiento> DetallesMantenimientos => Set<DetalleMantenimiento>();
    public DbSet<Prestamo> Prestamos => Set<Prestamo>();
    public DbSet<DetallePrestamo> DetallesPrestamos => Set<DetallePrestamo>();
    public DbSet<Contrato> Contratos => Set<Contrato>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<ConfiguracionSistema> ConfiguracionesSistema => Set<ConfiguracionSistema>();
    public DbSet<AvisoDisponibilidad> AvisosDisponibilidad => Set<AvisoDisponibilidad>();
    public DbSet<ComentarioEquipo> ComentariosEquipos => Set<ComentarioEquipo>();
    public DbSet<CodigoAutenticacion> CodigosAutenticacion => Set<CodigoAutenticacion>();

    public Task<IAsyncDisposable> RunAsSystemAsync(CancellationToken cancellationToken = default) =>
        RowLevelSecurityInterceptor.RunAsSystemAsync(this, cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasPostgresEnum<EstadoPrestamo>(PostgresEnumNames.EstadoPrestamo);
        modelBuilder.HasPostgresEnum<TipoUsuario>(PostgresEnumNames.TipoUsuario);
        modelBuilder.HasPostgresEnum<EstadoEquipo>(PostgresEnumNames.EstadoEquipo);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        ApplyUtcDateTimeConverter(modelBuilder);
    }

    private static void ApplyUtcDateTimeConverter(ModelBuilder modelBuilder)
    {
        var converter = new ValueConverter<DateTime, DateTime>(
            value => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc),
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        );

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            foreach (var property in entityType.GetProperties())
                if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                    property.SetValueConverter(converter);
    }
}
