using Ardalis.Result;
using UCB_Hold.Server.Shared.Caching;
using UCB_Hold.Server.Shared.Search;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class GrupoEquipoBusqueda
{
    private static readonly TimeSpan SearchTtl = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan VersionTtl = TimeSpan.FromDays(30);
    private static readonly string[] SearchFields = ["Nombre", "Modelo", "Marca"];

    private readonly IGrupoEquipoRepository _repository;
    private readonly CacheRepository _cache;
    private readonly ISearchIndex<GrupoEquipoDto> _index;

    public GrupoEquipoBusqueda(
        IGrupoEquipoRepository repository,
        CacheRepository cache,
        ISearchIndex<GrupoEquipoDto> index
    )
    {
        _repository = repository;
        _cache = cache;
        _index = index;
    }

    public virtual async Task<Result<List<GrupoEquipoDto>>> Search(
        string? nombre = null,
        string? categoria = null
    )
    {
        if (_index.Enabled && !string.IsNullOrWhiteSpace(nombre))
            return await SearchInIndex(nombre, categoria);

        return await SearchInDatabase(nombre, categoria);
    }

    public async Task Indexar(GrupoEquipoDto grupo)
    {
        await BumpVersion();
        if (grupo.Id is int id)
            await _index.Index(id, grupo);
    }

    public async Task Quitar(int id)
    {
        await BumpVersion();
        await _index.Remove(id);
    }

    private async Task<Result<List<GrupoEquipoDto>>> SearchInIndex(string nombre, string? categoria)
    {
        var found = await _index.Search(new SearchQuery(nombre, SearchFields));

        if (!found.IsSuccess)
            return await SearchInDatabase(nombre, categoria);

        return Result<List<GrupoEquipoDto>>.Success(await _repository.GetByIds([.. found.Value], categoria));
    }

    private async Task<Result<List<GrupoEquipoDto>>> SearchInDatabase(string? nombre, string? categoria)
    {
        var cacheKey = CacheKeys.GrupoEquipoSearch(nombre ?? string.Empty, categoria, await GetVersion());
        var cached = await _cache.Get<List<GrupoEquipoDto>>(cacheKey);

        if (cached.IsSuccess)
            return Result<List<GrupoEquipoDto>>.Success(cached.Value);

        var results = await _repository.Search(nombre, categoria);
        _ = await _cache.Set(cacheKey, results, SearchTtl);

        return Result<List<GrupoEquipoDto>>.Success(results);
    }

    private async Task<long> GetVersion()
    {
        var result = await _cache.Get<long>(CacheKeys.GrupoEquipoVersion);
        return result.IsSuccess ? result.Value : 0;
    }

    private async Task BumpVersion()
    {
        var next = await GetVersion() + 1;
        _ = await _cache.Set(CacheKeys.GrupoEquipoVersion, next, VersionTtl);
    }
}
