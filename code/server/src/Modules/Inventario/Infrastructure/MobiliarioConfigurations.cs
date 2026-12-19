using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

internal sealed class MuebleConfiguration : IEntityTypeConfiguration<Mueble>
{
    public void Configure(EntityTypeBuilder<Mueble> entity)
    {
        entity.ToTable("muebles");
        entity.Property(e => e.IdAmbiente).HasColumnName("id_ambiente");
        entity.HasOne(e => e.Ambiente).WithMany().HasForeignKey(e => e.IdAmbiente).OnDelete(DeleteBehavior.Restrict);
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id_mueble");
        entity.Property(e => e.Nombre).IsRequired().HasMaxLength(255).HasColumnName(DatabaseColumns.Nombre);
        entity.Property(e => e.Tipo).HasMaxLength(255).HasColumnName("tipo");
        entity.Property(e => e.Ubicacion).HasMaxLength(255).HasColumnName("ubicacion");
        entity.Property(e => e.NumeroGaveteros).HasDefaultValue(0).HasColumnName("numero_gaveteros");
        entity.Property(e => e.Longitud).HasColumnName("longitud");
        entity.Property(e => e.Profundidad).HasColumnName("profundidad");
        entity.Property(e => e.Altura).HasColumnName("altura");
        entity.Property(e => e.Costo).HasColumnName("costo");
        entity.Property(e => e.EstadoEliminado).HasColumnName(DatabaseColumns.EstadoEliminado);
        entity.HasIndex(e => new { e.Nombre, e.EstadoEliminado });
        entity.HasIndex(e => e.Nombre).IsUnique();
        entity.HasQueryFilter(e => !e.EstadoEliminado);
    }
}

internal sealed class GaveteroConfiguration : IEntityTypeConfiguration<Gavetero>
{
    public void Configure(EntityTypeBuilder<Gavetero> entity)
    {
        entity.ToTable("gaveteros");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id_gavetero");
        entity.Property(e => e.Nombre).IsRequired().HasMaxLength(255).HasColumnName(DatabaseColumns.Nombre);
        entity.Property(e => e.Tipo).HasMaxLength(255).HasColumnName("tipo");
        entity.Property(e => e.IdMueble).HasColumnName("id_mueble");
        entity.Property(e => e.Longitud).HasColumnName("longitud");
        entity.Property(e => e.Profundidad).HasColumnName("profundidad");
        entity.Property(e => e.Altura).HasColumnName("altura");
        entity.Property(e => e.EstadoEliminado).HasColumnName(DatabaseColumns.EstadoEliminado);
        entity.HasOne(e => e.Mueble).WithMany().HasForeignKey(e => e.IdMueble).IsRequired();
        entity.HasIndex(e => new { e.Nombre, e.IdMueble, e.EstadoEliminado });
        entity.HasIndex(e => e.Nombre).IsUnique();
        entity.HasQueryFilter(e => !e.EstadoEliminado);
    }
}
