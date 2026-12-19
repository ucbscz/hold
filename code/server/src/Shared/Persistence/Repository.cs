using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Shared.Persistence;

public class Repository<TEntity, TDto> : IRepository<TEntity, TDto>
    where TEntity : Entity
    where TDto : class
{
    protected readonly ApplicationDbContext DbContext;
    private readonly IMapper<TEntity, TDto> _mapper;

    public Repository(ApplicationDbContext dbContext, IMapper<TEntity, TDto> mapper)
    {
        DbContext = dbContext;
        _mapper = mapper;
    }

    protected IQueryable<TDto> ProjectTo(IQueryable<TEntity> source) => _mapper.ProjectTo(source);

    public virtual async Task Add(TEntity entity)
    {
        entity.EstadoEliminado = false;
        DbContext.Add(entity);
        await DbContext.SaveChangesAsync();
    }

    public virtual async Task<bool> Update(TEntity entity)
    {
        var existing = await DbContext.Set<TEntity>().FirstOrDefaultAsync(e => e.Id == entity.Id);

        if (existing == null)
            return false;

        DbContext.Entry(existing).CurrentValues.SetValues(entity);
        existing.EstadoEliminado = false;
        await DbContext.SaveChangesAsync();
        return true;
    }

    public virtual async Task<bool> Delete(int id)
    {
        var entity = await DbContext.Set<TEntity>().FirstOrDefaultAsync(e => e.Id == id);

        if (entity == null)
            return false;

        await SoftDelete(entity);
        await DbContext.SaveChangesAsync();
        return true;
    }

    internal async Task SoftDelete(TEntity entity)
    {
        entity.EstadoEliminado = true;
        await CascadeDelete(entity);
    }

    protected async Task CascadeThrough<TChild, TChildDto>(
        Repository<TChild, TChildDto> childRepository,
        Expression<Func<TChild, bool>> dependents
    )
        where TChild : Entity
        where TChildDto : class
    {
        var children = await DbContext.Set<TChild>().Where(dependents).ToListAsync();

        foreach (var child in children)
            await childRepository.SoftDelete(child);
    }

    protected async Task CascadeLeaf<TChild>(Expression<Func<TChild, bool>> dependents)
        where TChild : Entity
    {
        var children = await DbContext.Set<TChild>().Where(dependents).ToListAsync();

        foreach (var child in children)
            child.EstadoEliminado = true;
    }

    protected virtual Task CascadeDelete(TEntity entity) => Task.CompletedTask;

    public virtual Task<TDto?> Get(int id) =>
        _mapper.ProjectTo(DbContext.Set<TEntity>().AsNoTracking().Where(e => e.Id == id)).FirstOrDefaultAsync();

    public virtual Task<List<TDto>> GetAll() =>
        _mapper.ProjectTo(DbContext.Set<TEntity>().AsNoTracking()).ToListAsync();

    public Task<List<TDto>> GetPage(int page, int pageSize)
    {
        var (skip, take) = Paginacion.Rango(page, pageSize);
        return _mapper
            .ProjectTo(DbContext.Set<TEntity>().AsNoTracking().OrderBy(e => e.Id).Skip(skip).Take(take))
            .ToListAsync();
    }
}
