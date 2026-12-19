using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

internal sealed class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> entity)
    {
        entity.ToTable("categorias");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id_categoria");
        entity.Property(e => e.Nombre).IsRequired().HasMaxLength(255).HasColumnName(DatabaseColumns.Nombre);
        entity.Property(e => e.EstadoEliminado).HasColumnName(DatabaseColumns.EstadoEliminado);
        entity.HasIndex(e => new { e.Nombre, e.EstadoEliminado });
        entity.HasQueryFilter(e => !e.EstadoEliminado);
    }
}

internal sealed class AmbienteConfiguration : IEntityTypeConfiguration<Ambiente>
{
    public void Configure(EntityTypeBuilder<Ambiente> entity)
    {
        entity.ToTable("ambientes");
        entity.Property(e => e.CarnetAdministrador).HasColumnName("carnet_administrador").HasMaxLength(64);
        entity.HasOne(e => e.Administrador).WithMany().HasForeignKey(e => e.CarnetAdministrador).HasPrincipalKey(e => e.Carnet).OnDelete(DeleteBehavior.Restrict);
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id_ambiente");
        entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(255).IsRequired();
        entity.Property(e => e.EstadoEliminado).HasColumnName("estado_eliminado");
        entity.HasIndex(e => e.Nombre).IsUnique();
        entity.HasQueryFilter(e => !e.EstadoEliminado);
    }
}

internal sealed class ProcedenciaConfiguration : IEntityTypeConfiguration<Procedencia>
{
    public void Configure(EntityTypeBuilder<Procedencia> entity)
    {
        entity.ToTable("procedencias");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id_procedencia");
        entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(255).IsRequired();
        entity.Property(e => e.EstadoEliminado).HasColumnName("estado_eliminado");
        entity.HasIndex(e => e.Nombre).IsUnique();
        entity.HasQueryFilter(e => !e.EstadoEliminado);
    }
}
