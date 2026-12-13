using Ardalis.Result;
using FluentValidation;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Usuarios.Infrastructure;
using UCB_Hold.Server.Shared.Caching;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public class UsuarioService : Service<UsuarioEntity, UsuarioRepository, UsuarioDto>
{
    private static readonly TimeSpan UsuarioCacheTtl = TimeSpan.FromMinutes(30);

    private readonly AuditLogService _audit;
    private readonly UsuarioMapper _mapper;
    private readonly CacheRepository _cacheRepository;
    private readonly UsuarioReadRepository _queries;
    private readonly UsuarioUnicidad _unicidad;
    private readonly UsuarioCarreras _carreras;
    private readonly ProfileDocumentProtector _documents;
    private readonly UsuarioRegistroService _registro;

    public UsuarioService(
        UsuarioRepository repository,
        UsuarioMapper mapper,
        IValidator<UsuarioDto> validator,
        CacheRepository cacheRepository,
        AuditLogService audit,
        UsuarioReadRepository queries,
        UsuarioUnicidad unicidad,
        UsuarioCarreras carreras,
        ProfileDocumentProtector documents,
        UsuarioRegistroService registro
    )
        : base(repository, validator, mapper, audit)
    {
        _audit = audit;
        _mapper = mapper;
        _cacheRepository = cacheRepository;
        _queries = queries;
        _unicidad = unicidad;
        _carreras = carreras;
        _documents = documents;
        _registro = registro;
    }

    public Task<Result<List<UsuarioDto>>> GetAll(
        int page,
        int pageSize,
        CancellationToken cancellationToken
    ) => Repository.GetPage(page, pageSize, cancellationToken);

    public override Task<Result<UsuarioDto>> Create(UsuarioDto dto) =>
        _registro.Create(dto);

    public async Task<Result<UsuarioDto>> Update(
        string carnet,
        UsuarioDto dto,
        string? callerCarnet,
        bool isAdmin = false,
        bool isLabAdmin = false,
        CancellationToken cancellationToken = default
    )
    {
        if (!isAdmin && !string.Equals(callerCarnet, carnet, StringComparison.Ordinal))
            return Result<UsuarioDto>.Forbidden();

        var existing = await Repository.GetTrackedByCarnet(carnet, cancellationToken);

        if (existing == null)
            return Result<UsuarioDto>.NotFound();

        var previous = await ToDtoWithCarrera(existing, cancellationToken);

        if (!isAdmin)
            PreserveTraceableFields(dto, existing);

        dto.Rol = dto.Rol?.Trim().ToLowerInvariant();

        var validation = await Validator.ValidateAsync(dto, cancellationToken);

        if (!validation.IsValid)
            return validation.ToResult<UsuarioDto>();

        if (isLabAdmin && (ManagementRoles.Includes(existing.Rol) || ManagementRoles.Includes(dto.Rol)))
            return Result<UsuarioDto>.Forbidden();
        dto.Bloqueado = existing.Bloqueado;
        dto.MotivoBloqueo = existing.MotivoBloqueo;

        var conflict = await _unicidad.ConflictoDeTelefono(dto.Telefono, carnet, cancellationToken);
        if (conflict != null)
            return conflict;

        await ApplyChanges(dto, existing, isAdmin, cancellationToken);
        await Repository.UpdateEntity(existing, cancellationToken: cancellationToken);

        return Result<UsuarioDto>.Success(
            await RecordUpdate(carnet, previous, existing, cancellationToken)
        );
    }

    private async Task ApplyChanges(
        UsuarioDto dto,
        UsuarioEntity existing,
        bool isAdmin,
        CancellationToken cancellationToken
    )
    {
        if (isAdmin)
            await _carreras.Resolve(dto, cancellationToken);
        _documents.Protect(dto, existing);
        _mapper.Update(dto, existing);

        if (isAdmin && (dto.IdCarrera ?? 0) > 0)
            existing.IdCarrera = dto.IdCarrera!.Value;

        if (!string.IsNullOrWhiteSpace(dto.Contrasena))
            existing.Contrasena = PasswordHashing.Hash(dto.Contrasena);
    }

    private async Task<UsuarioDto> RecordUpdate(
        string carnet,
        UsuarioDto previous,
        UsuarioEntity existing,
        CancellationToken cancellationToken
    )
    {
        var resultDto = await ToDtoWithCarrera(existing, cancellationToken);
        var auditDetail = AuditChangeDetail.Build(previous, resultDto);
        ProfileDocuments.Clear(resultDto);

        _ = await _cacheRepository.Remove(CacheKeys.Usuario(carnet), cancellationToken);
        await _audit.Log(
            AuditAccion.Editar,
            typeof(UsuarioEntity).Name,
            carnet,
            auditDetail
        );

        return resultDto;
    }

    private async Task<UsuarioDto> ToDtoWithCarrera(
        UsuarioEntity user,
        CancellationToken cancellationToken
    )
    {
        var dto = _mapper.ToDto(user);
        dto.CarreraNombre = await _carreras.Nombre(user.IdCarrera, cancellationToken);
        return dto;
    }

    public async Task<Result<UsuarioDto>> UpdateProfile(
        string carnet,
        UsuarioDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var result = await Update(
            carnet,
            dto,
            carnet,
            cancellationToken: cancellationToken
        );

        return result.IsSuccess
            ? await GetProfile(carnet, cancellationToken)
            : result;
    }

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
        var cacheResult = await _cacheRepository.Get<UsuarioDto>(cacheKey, cancellationToken);

        if (cacheResult.IsSuccess)
            return Result<UsuarioDto>.Success(cacheResult.Value);

        var user = await _queries.GetByCarnet(carnet, cancellationToken);

        if (user == null)
            return Result<UsuarioDto>.NotFound();

        var dto = await ToDtoWithCarrera(user, cancellationToken);
        ProfileDocuments.Clear(dto);

        _ = await _cacheRepository.Set(cacheKey, dto, UsuarioCacheTtl, cancellationToken);

        return Result<UsuarioDto>.Success(dto);
    }

    public async Task<Result<UsuarioDto>> GetProfile(
        string carnet,
        CancellationToken cancellationToken = default
    )
    {
        var user = await _queries.GetByCarnet(carnet, cancellationToken);

        if (user == null)
            return Result<UsuarioDto>.NotFound();

        var dto = await ToDtoWithCarrera(user, cancellationToken);
        _documents.Reveal(dto, user);
        return Result<UsuarioDto>.Success(dto);
    }

    public async Task<Result<object>> Delete(
        string carnet,
        CancellationToken cancellationToken = default
    )
    {
        var previous = await Repository.GetTrackedByCarnet(carnet, cancellationToken);
        var previousDto = previous == null ? null : _mapper.ToDto(previous);
        var deleteResult = await Repository.Delete(carnet, cancellationToken);

        if (deleteResult.IsSuccess)
        {
            _ = await _cacheRepository.Remove(CacheKeys.Usuario(carnet), CancellationToken.None);
            await _audit.Log(
                AuditAccion.Eliminar,
                typeof(UsuarioEntity).Name,
                carnet,
                AuditChangeDetail.BuildDeleted(previousDto)
            );
        }

        return deleteResult;
    }

    private static void PreserveTraceableFields(UsuarioDto dto, UsuarioEntity existing)
    {
        dto.Carnet = existing.Carnet;
        dto.Nombre = existing.Nombre;
        dto.ApellidoPaterno = existing.ApellidoPaterno;
        dto.ApellidoMaterno = existing.ApellidoMaterno;
        dto.Email = existing.Email;
        dto.IdCarrera = existing.IdCarrera;
        dto.Rol = existing.Rol.ToString().ToLowerInvariant();
    }
}
