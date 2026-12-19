using System.Globalization;
using Ardalis.Result;
using FluentValidation;
using GaveteroEntity = UCB_Hold.Server.Modules.Inventario.Domain.Gavetero;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class GaveteroService : Service<GaveteroEntity, IGaveteroRepository, GaveteroDto>
{
    private readonly IAuditTrail _audit;

    public GaveteroService(
        IGaveteroRepository repository,
        IMapper<GaveteroEntity, GaveteroDto> mapper,
        IValidator<GaveteroDto> validator,
        IAuditTrail audit
    )
        : base(repository, validator, mapper, audit) => _audit = audit;

    public override async Task<Result<GaveteroDto>> Create(GaveteroDto dto)
    {
        var validation = await Validator.ValidateAsync(dto);

        if (!validation.IsValid)
            return validation.ToResult<GaveteroDto>();

        var entity = await ToEntityInMueble(dto);
        var result = await CreateEntity(entity);

        if (result.IsSuccess)
        {
            await Repository.RecalcMuebleCount(entity.IdMueble);
            await _audit.Created(Entidad, result.Value?.Id?.ToString(CultureInfo.InvariantCulture), result.Value);
        }

        return result;
    }

    public override async Task<Result<GaveteroDto>> Update(int id, GaveteroDto dto)
    {
        var previous = await Repository.Get(id);
        var validation = await Validator.ValidateAsync(dto);

        if (!validation.IsValid)
            return validation.ToResult<GaveteroDto>();

        var previousMuebleId = await Repository.GetMuebleByGavetero(id);
        var entity = await ToEntityInMueble(dto);
        entity.Id = id;
        var result = await UpdateEntity(entity);

        if (result.IsSuccess)
        {
            await RecalcMuebles(entity.IdMueble, previousMuebleId);
            await _audit.Updated(Entidad, id.ToString(CultureInfo.InvariantCulture), previous.IsSuccess ? previous.Value : null, result.Value);
        }

        return result;
    }

    public override async Task<Result<object>> Delete(int id)
    {
        var muebleId = await Repository.GetMuebleByGavetero(id);
        var result = await base.Delete(id);

        if (result.IsSuccess && muebleId.HasValue)
            await Repository.RecalcMuebleCount(muebleId.Value);

        return result;
    }

    public async Task<Result<List<GaveteroDto>>> GetByMueble(int muebleId) =>
        Result<List<GaveteroDto>>.Success(await Repository.GetByMueble(muebleId));

    private static string Entidad => typeof(GaveteroEntity).Name;

    private async Task<GaveteroEntity> ToEntityInMueble(GaveteroDto dto)
    {
        var entity = MapToEntity(dto);
        entity.IdMueble = await Repository.GetMuebleByNombre(dto.NombreMueble!) ?? 0;
        return entity;
    }

    private async Task RecalcMuebles(int muebleId, int? previousMuebleId)
    {
        await Repository.RecalcMuebleCount(muebleId);

        if (previousMuebleId.HasValue && previousMuebleId.Value != muebleId)
            await Repository.RecalcMuebleCount(previousMuebleId.Value);
    }
}
