using Ardalis.Result;
using UCB_Hold.Server.Shared.Caching;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class UsuarioConsultaService(
    IUsuarioRepository repository,
    UsuarioCarreras carreras,
    ProfileDocumentProtector documents,
    CacheRepository cacheRepository
)
{
    private static readonly TimeSpan UsuarioCacheTtl = TimeSpan.FromMinutes(30);

    public async Task<Result<List<UsuarioDto>>> GetAll(
        int page,
        int pageSize,
        CancellationToken cancellationToken
    ) => Result<List<UsuarioDto>>.Success(await repository.GetPage(page, pageSize, cancellationToken));

    public async Task<Result<UsuarioDto>> GetVisible(
        string carnet,
        string carnetActual,
        bool puedeGestionar,
        CancellationToken cancellationToken = default
    ) =>
        puedeGestionar || carnetActual == carnet
            ? await Get(carnet, cancellationToken)
            : Result<UsuarioDto>.Forbidden();

    public async Task<Result<UsuarioDto>> Get(
        string carnet,
        CancellationToken cancellationToken = default
    )
    {
        var cacheKey = CacheKeys.Usuario(carnet);
        var cacheResult = await cacheRepository.Get<UsuarioDto>(cacheKey, cancellationToken);

        if (cacheResult.IsSuccess)
            return Result<UsuarioDto>.Success(cacheResult.Value);

        var user = await repository.GetByCarnet(carnet, cancellationToken);

        if (user == null)
            return Result<UsuarioDto>.NotFound();

        var dto = await carreras.ToDto(user, cancellationToken);
        ProfileDocuments.Clear(dto);

        _ = await cacheRepository.Set(cacheKey, dto, UsuarioCacheTtl, cancellationToken);

        return Result<UsuarioDto>.Success(dto);
    }

    public async Task<Result<UsuarioDto>> GetProfile(
        string carnet,
        CancellationToken cancellationToken = default
    )
    {
        var user = await repository.GetByCarnet(carnet, cancellationToken);

        if (user == null)
            return Result<UsuarioDto>.NotFound();

        var dto = await carreras.ToDto(user, cancellationToken);
        documents.Reveal(dto, user);
        return Result<UsuarioDto>.Success(dto);
    }
}
