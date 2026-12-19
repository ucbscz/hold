using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public sealed class CatalogoInventarioRepository<TEntity>(
    ApplicationDbContext db,
    IMapper<TEntity, CatalogoInventarioDto> mapper
) : Repository<TEntity, CatalogoInventarioDto>(db, mapper), ICatalogoInventarioRepository<TEntity>
    where TEntity : Entity, ICatalogoInventario
{
    public Task<bool> NombreEnUso(int id, string nombre) =>
        DbContext.Set<TEntity>()
            .IgnoreQueryFilters()
            .AnyAsync(e => e.Id != id && EF.Property<string>(e, nameof(ICatalogoInventario.Nombre)) == nombre);

    public async Task<bool> Asignado(int id) =>
        typeof(TEntity) == typeof(Ambiente)
            ? await DbContext.Equipos.IgnoreQueryFilters().AnyAsync(e => e.IdAmbiente == id)
                || await DbContext.Muebles.IgnoreQueryFilters().AnyAsync(m => m.IdAmbiente == id)
            : await DbContext.Equipos.IgnoreQueryFilters().AnyAsync(e => e.IdProcedencia == id);
}
