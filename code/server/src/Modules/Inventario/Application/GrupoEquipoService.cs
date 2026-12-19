using Ardalis.Result;
using FluentValidation;
using GrupoEquipoEntity = UCB_Hold.Server.Modules.Inventario.Domain.GrupoEquipo;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class GrupoEquipoService : Service<GrupoEquipoEntity, IGrupoEquipoRepository, GrupoEquipoDto>
{
    private const int MaxComponentPage = 10000;
    private const string PaginaInvalida = "Página o grupo no válido";

    private readonly GrupoEquipoBusqueda _busqueda;

    public GrupoEquipoService(
        IGrupoEquipoRepository repository,
        IMapper<GrupoEquipoEntity, GrupoEquipoDto> mapper,
        IValidator<GrupoEquipoDto> validator,
        IAuditTrail audit,
        GrupoEquipoBusqueda busqueda
    )
        : base(repository, validator, mapper, audit) => _busqueda = busqueda;

    public override async Task<Result<GrupoEquipoDto>> Create(GrupoEquipoDto dto)
    {
        await ResolveCategoria(dto);
        return await base.Create(dto);
    }

    public override async Task<Result<GrupoEquipoDto>> Update(int id, GrupoEquipoDto dto)
    {
        dto.Id = id;
        await ResolveCategoria(dto);
        return await base.Update(id, dto);
    }

    public override async Task<Result<object>> Delete(int id)
    {
        var result = await base.Delete(id);

        if (result.IsSuccess)
            await _busqueda.Quitar(id);

        return result;
    }

    public async Task<Result<List<ComponenteDto>>> GetComponents(int id, int page, CancellationToken token) =>
        IsValidComponentPage(id, page)
            ? Result<List<ComponenteDto>>.Success(await Repository.GetComponents(id, page, token))
            : Result<List<ComponenteDto>>.Error(PaginaInvalida);

    protected override async Task<Result<GrupoEquipoDto>> CreateEntity(GrupoEquipoEntity entity) =>
        await Reindex(await base.CreateEntity(entity));

    protected override async Task<Result<GrupoEquipoDto>> UpdateEntity(GrupoEquipoEntity entity) =>
        await Reindex(await base.UpdateEntity(entity));

    private async Task<Result<GrupoEquipoDto>> Reindex(Result<GrupoEquipoDto> result)
    {
        if (result.IsSuccess)
            await _busqueda.Indexar(result.Value);

        return result;
    }

    private async Task ResolveCategoria(GrupoEquipoDto dto)
    {
        if (NeedsCategoriaByName(dto))
            dto.IdCategoria = await Repository.FindCategoriaIdByNombre(dto.NombreCategoria!);
    }

    private static bool NeedsCategoriaByName(GrupoEquipoDto dto) =>
        dto.IdCategoria is not > 0 && !string.IsNullOrWhiteSpace(dto.NombreCategoria);

    private static bool IsValidComponentPage(int id, int page) =>
        id > 0 && page is >= 1 and <= MaxComponentPage;
}
