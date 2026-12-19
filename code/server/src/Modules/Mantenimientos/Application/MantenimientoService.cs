using System.Globalization;
using Ardalis.Result;
using FluentValidation;
using MantenimientoEntity = UCB_Hold.Server.Modules.Mantenimientos.Domain.Mantenimiento;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Mantenimientos.Application;

public class MantenimientoService
    : Service<MantenimientoEntity, IMantenimientoRepository, MantenimientoDto>
{
    private const string HorarioOcupado =
        "Uno o más equipos ya están reservados o en mantenimiento durante ese horario";

    private readonly IAuditTrail _audit;
    private readonly IEmpresaMantenimientoRepository _empresas;
    private readonly EstadoMantenimientoService _estadoJob;
    private readonly EquiposDeMantenimiento _equipos;

    public MantenimientoService(
        IMantenimientoRepository repository,
        IEmpresaMantenimientoRepository empresas,
        IMapper<MantenimientoEntity, MantenimientoDto> mapper,
        IValidator<MantenimientoDto> validator,
        IAuditTrail audit,
        EstadoMantenimientoService estadoJob,
        EquiposDeMantenimiento equipos
    )
        : base(repository, validator, mapper, audit)
    {
        _audit = audit;
        _empresas = empresas;
        _estadoJob = estadoJob;
        _equipos = equipos;
    }

    private static string Entidad => typeof(MantenimientoEntity).Name;

    public override async Task<Result<MantenimientoDto>> Create(MantenimientoDto dto)
    {
        var rejection = await Reject(dto, null);
        if (rejection != null)
            return rejection;

        var entity = MapToEntity(dto);
        var result = await CreateEntity(entity);
        if (!result.IsSuccess)
            return result;

        await _equipos.Agregar(entity.Id, dto);
        await _estadoJob.Execute(CancellationToken.None);
        await _audit.Created(Entidad, result.Value?.Id?.ToString(CultureInfo.InvariantCulture), dto);
        return result;
    }

    public override async Task<Result<MantenimientoDto>> Update(int id, MantenimientoDto dto)
    {
        var previous = await Repository.Get(id);
        var rejection = await Reject(dto, id);
        if (rejection != null)
            return rejection;

        dto.Id = id;
        var result = await UpdateEntity(MapToEntity(dto));
        if (!result.IsSuccess)
            return result;

        await _equipos.Reemplazar(id, dto);
        await _estadoJob.Execute(CancellationToken.None);
        return await RecordUpdate(id, previous);
    }

    public override async Task<Result<object>> Delete(int id)
    {
        var result = await base.Delete(id);

        if (result.IsSuccess)
            await _estadoJob.Execute(CancellationToken.None);

        return result;
    }

    private async Task<Result<MantenimientoDto>?> Reject(MantenimientoDto dto, int? id)
    {
        await ResolveEmpresa(dto);
        var validation = await Validator.ValidateAsync(dto);

        if (!validation.IsValid)
            return validation.ToResult<MantenimientoDto>();

        return await _equipos.HayConflicto(dto, id) ? Result<MantenimientoDto>.Error(HorarioOcupado) : null;
    }

    private async Task<Result<MantenimientoDto>> RecordUpdate(int id, Result<MantenimientoDto> previous)
    {
        var updated = await Repository.Get(id);
        var before = previous.IsSuccess && updated.IsSuccess ? previous.Value : null;

        await _audit.Updated(Entidad, id.ToString(CultureInfo.InvariantCulture), before, updated.Value);
        return updated;
    }

    private async Task ResolveEmpresa(MantenimientoDto dto)
    {
        if (dto.IdEmpresa is not > 0 && !string.IsNullOrWhiteSpace(dto.NombreEmpresaMantenimiento))
            dto.IdEmpresa = await _empresas.FindIdByNombre(dto.NombreEmpresaMantenimiento);
    }
}
