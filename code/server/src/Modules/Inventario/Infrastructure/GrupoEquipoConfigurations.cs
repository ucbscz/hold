using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

internal sealed class GrupoEquipoConfiguration : IEntityTypeConfiguration<GrupoEquipo>
{
    public void Configure(EntityTypeBuilder<GrupoEquipo> entity)
    {
        entity.ToTable("grupos_equipos");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id_grupo_equipo");
        entity.Property(e => e.Nombre).IsRequired().HasMaxLength(256).HasColumnName(DatabaseColumns.Nombre);
        entity.Property(e => e.Modelo).IsRequired().HasMaxLength(512).HasColumnName("modelo");
        entity.Property(e => e.Marca).IsRequired().HasMaxLength(256).HasColumnName("marca");
        entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(2048).HasColumnName(DatabaseColumns.Descripcion);
        entity.Property(e => e.UrlDataSheet).HasMaxLength(2048).HasColumnName("url_data_sheet");
        entity.Property(e => e.UrlImagen).IsRequired().HasMaxLength(2048).HasColumnName("url_imagen");
        entity.Property(e => e.CostoPromedio).HasPrecision(10, 2).HasColumnName("costo_promedio");
        entity.Property(e => e.Cantidad).HasDefaultValue(0).HasColumnName("cantidad");
        entity.Property(e => e.TiempoMaximoPrestamoDias).HasDefaultValue(7).HasColumnName("tiempo_max_prestamo_dias");
        entity.Property(e => e.IdCategoria).HasColumnName("id_categoria");
        entity.Property(e => e.EstadoEliminado).HasColumnName(DatabaseColumns.EstadoEliminado);
        entity.HasOne(e => e.Categoria).WithMany().HasForeignKey(e => e.IdCategoria).IsRequired();
        entity.Property(e => e.IdCarrera).HasColumnName("id_carrera");
        entity.HasOne(e => e.Carrera).WithMany().HasForeignKey(e => e.IdCarrera).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(e => new { e.IdCategoria, e.Nombre, e.Modelo, e.Marca, e.EstadoEliminado });
        entity.HasIndex(e => new { e.Nombre, e.Modelo, e.Marca }).IsUnique();
        entity.HasQueryFilter(e => !e.EstadoEliminado);
    }
}

internal sealed class ComentarioEquipoConfiguration : IEntityTypeConfiguration<ComentarioEquipo>
{
    public void Configure(EntityTypeBuilder<ComentarioEquipo> entity)
    {
        entity.ToTable("comentarios_equipos");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id_comentario_equipo");
        entity.Property(e => e.IdGrupoEquipo).HasColumnName("id_grupo_equipo");
        entity.Property(e => e.IdComentarioPadre).HasColumnName("id_comentario_padre");
        entity.Property(e => e.CarnetUsuario).HasColumnName("carnet_usuario").HasMaxLength(20);
        entity.Property(e => e.Contenido).HasColumnName("contenido").HasMaxLength(1024);
        entity.Property(e => e.FechaCreacion).HasColumnName("fecha_creacion");
        entity.Property(e => e.Likes).HasColumnName("likes").HasDefaultValue(0);
        entity.Property(e => e.LikedBy).HasColumnName("liked_by").HasColumnType("text").HasDefaultValue(string.Empty);
        entity.Property(e => e.EstadoEliminado).HasColumnName(DatabaseColumns.EstadoEliminado);
        entity.HasOne(e => e.GrupoEquipo).WithMany().HasForeignKey(e => e.IdGrupoEquipo).IsRequired();
        entity.HasOne(e => e.ComentarioPadre).WithMany().HasForeignKey(e => e.IdComentarioPadre).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(e => e.Usuario).WithMany().HasForeignKey(e => e.CarnetUsuario).IsRequired();
        entity.HasIndex(e => new { e.IdGrupoEquipo, e.FechaCreacion, e.EstadoEliminado });
        entity.HasIndex(e => new { e.IdComentarioPadre, e.EstadoEliminado });
        entity.HasQueryFilter(e => !e.EstadoEliminado);
    }
}
