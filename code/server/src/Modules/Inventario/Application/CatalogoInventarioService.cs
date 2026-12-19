using Ardalis.Result;
using FluentValidation;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public sealed class CatalogoInventarioService<TEntity>(
    ICatalogoInventarioRepository<TEntity> repository,
    IValidator<CatalogoInventarioDto> validator,
    IMapper<TEntity, CatalogoInventarioDto> mapper,
    IAuditTrail audit
) : Service<TEntity, ICatalogoInventarioRepository<TEntity>, CatalogoInventarioDto>(repository, validator, mapper, audit)
    where TEntity : Entity, ICatalogoInventario
{
    private const string NombreDuplicado = "Ya existe un registro con ese nombre";
    private const string CatalogoAsignado =
        "El registro está asignado a equipos o muebles; cambia su asignación antes de eliminarlo";

    protected override async Task<Result<CatalogoInventarioDto>> CreateEntity(TEntity entity) =>
        await NombreDisponible(entity)
            ? await base.CreateEntity(entity)
            : Result<CatalogoInventarioDto>.Conflict(NombreDuplicado);

    protected override async Task<Result<CatalogoInventarioDto>> UpdateEntity(TEntity entity) =>
        await NombreDisponible(entity)
            ? await base.UpdateEntity(entity)
            : Result<CatalogoInventarioDto>.Conflict(NombreDuplicado);

    public override async Task<Result<object>> Delete(int id) =>
        await Repository.Asignado(id) ? Result<object>.Conflict(CatalogoAsignado) : await base.Delete(id);

    private async Task<bool> NombreDisponible(TEntity entity)
    {
        entity.Nombre = entity.Nombre.Trim();
        return !await Repository.NombreEnUso(entity.Id, entity.Nombre);
    }
}
