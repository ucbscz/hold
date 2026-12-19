using System.Globalization;
using Ardalis.Result;
using FluentValidation;
using EquipoEntity = UCB_Hold.Server.Modules.Inventario.Domain.Equipo;
using UCB_Hold.Server.Shared.Configuration;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class EquipoService : Service<EquipoEntity, IEquipoRepository, EquipoDto>
{
    private readonly IAuditTrail _audit;
    private readonly EquipmentLabels _labels;
    private readonly IHistorialPrestamosEquipo _historial;
    private readonly RegionClock _clock;

    public EquipoService(
        IEquipoRepository repository,
        IMapper<EquipoEntity, EquipoDto> mapper,
        IValidator<EquipoDto> validator,
        IAuditTrail audit,
        EquipmentLabels labels,
        IHistorialPrestamosEquipo historial,
        RegionClock clock
    )
        : base(repository, validator, mapper, audit)
    {
        _audit = audit;
        _labels = labels;
        _historial = historial;
        _clock = clock;
    }

    protected override async Task<Result<EquipoDto>> CreateEntity(EquipoEntity entity)
    {
        entity.CodigoImt = await Repository.GetMaxCodigoImt() + 1;
        entity.FechaIngresoEquipo = _clock.DateOf(DateTime.UtcNow);
        entity.CodigoUcb = NormalizeCodigoUcb(entity.CodigoUcb);

        var duplicado = await DuplicateCodeMessage(entity);
        if (duplicado != null)
            return Result<EquipoDto>.Error(duplicado);

        var result = await base.CreateEntity(entity);
        if (result.IsSuccess)
            await Repository.RecalcGrupoStats(entity.IdGrupoEquipo);
        return result;
    }

    public override async Task<Result<EquipoDto>> Update(int id, EquipoDto dto)
    {
        var validation = await Validator.ValidateAsync(dto);

        if (!validation.IsValid)
            return validation.ToResult<EquipoDto>();

        var existing = await Repository.FindById(id);
        return existing == null ? Result<EquipoDto>.NotFound() : await Replace(existing, dto);
    }

    public override async Task<Result<object>> Delete(int id)
    {
        var existing = await Repository.FindById(id);

        if (existing == null)
            return Result<object>.NotFound();

        var result = await base.Delete(id);

        if (result.IsSuccess)
            await Repository.RecalcGrupoStats(existing.IdGrupoEquipo);

        return result;
    }

    public virtual async Task<Result<List<EquipoDto>>> GetByGrupo(int grupoId) =>
        Result<List<EquipoDto>>.Success(await Repository.GetByGrupo(grupoId));

    public virtual async Task<Result<List<EquipoDto>>> GetByGavetero(int gaveteroId) =>
        Result<List<EquipoDto>>.Success(await Repository.GetByGavetero(gaveteroId));

    public virtual async Task<Result<List<HistorialEquipoDto>>> GetHistorial(int equipoId) =>
        Result<List<HistorialEquipoDto>>.Success(await _historial.GetHistorial(equipoId));

    private async Task<string?> DuplicateCodeMessage(EquipoEntity entity)
    {
        if (entity.CodigoUcb != null && await Repository.ExistsByCodigoUcb(entity.CodigoUcb))
            return _labels.DuplicateOrganizationCode;

        return await Repository.ExistsByCodigoImt(entity.CodigoImt) ? _labels.DuplicateInternalCode : null;
    }

    private async Task<Result<EquipoDto>> Replace(EquipoEntity existing, EquipoDto dto)
    {
        var previous = MapToDto(existing);
        var entity = MergeWithExisting(dto, existing);

        if (entity.CodigoUcb != null && await Repository.ExistsByCodigoUcb(entity.CodigoUcb, existing.Id))
            return Result<EquipoDto>.Error(_labels.DuplicateOrganizationCode);

        var result = await UpdateEntity(entity);

        if (result.IsSuccess)
            await AfterUpdate(existing, entity, previous, result.Value);

        return result;
    }

    private async Task AfterUpdate(EquipoEntity existing, EquipoEntity updated, EquipoDto previous, EquipoDto current)
    {
        await Repository.RecalcGrupoStats(updated.IdGrupoEquipo);

        if (existing.IdGrupoEquipo != updated.IdGrupoEquipo)
            await Repository.RecalcGrupoStats(existing.IdGrupoEquipo);

        await _audit.Updated(
            typeof(EquipoEntity).Name,
            existing.Id.ToString(CultureInfo.InvariantCulture),
            previous,
            current
        );
    }

    private EquipoEntity MergeWithExisting(EquipoDto dto, EquipoEntity existing)
    {
        var entity = MapToEntity(dto);
        entity.Id = existing.Id;
        entity.CodigoImt = existing.CodigoImt;
        entity.FechaIngresoEquipo = existing.FechaIngresoEquipo;
        entity.EstadoEliminado = existing.EstadoEliminado;
        entity.CodigoUcb = NormalizeCodigoUcb(entity.CodigoUcb);
        return entity;
    }

    private static string? NormalizeCodigoUcb(string? codigo) =>
        string.IsNullOrWhiteSpace(codigo) ? null : codigo.Trim().ToUpperInvariant();
}
