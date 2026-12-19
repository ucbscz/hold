using Ardalis.Result;
using FluentValidation;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Shared.Caching;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public class UsuarioService(
    IUsuarioRepository repository,
    UsuarioMapper mapper,
    IValidator<UsuarioDto> validator,
    CacheRepository cacheRepository,
    IAuditLogger audit,
    UsuarioUnicidad unicidad,
    UsuarioCarreras carreras,
    UsuarioEdicion edicion,
    UsuarioConsultaService consultas
)
{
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

        var existing = await repository.GetTrackedByCarnet(carnet, cancellationToken);

        if (existing == null)
            return Result<UsuarioDto>.NotFound();

        var previous = await carreras.ToDto(existing, cancellationToken);
        var rejection = await Reject(dto, existing, isAdmin, isLabAdmin, cancellationToken);
        if (rejection != null)
            return rejection;

        await edicion.Apply(dto, existing, isAdmin, cancellationToken);
        await repository.UpdateEntity(existing, cancellationToken: cancellationToken);

        return Result<UsuarioDto>.Success(await RecordUpdate(carnet, previous, existing, cancellationToken));
    }

    public async Task<Result<UsuarioDto>> UpdateProfile(
        string carnet,
        UsuarioDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var result = await Update(carnet, dto, carnet, cancellationToken: cancellationToken);

        return result.IsSuccess ? await consultas.GetProfile(carnet, cancellationToken) : result;
    }

    public async Task<Result<object>> Delete(string carnet, CancellationToken cancellationToken = default)
    {
        var previous = await repository.GetTrackedByCarnet(carnet, cancellationToken);
        var previousDto = previous == null ? null : mapper.ToDto(previous);
        var deleteResult = await repository.Delete(carnet, cancellationToken);

        if (deleteResult.IsSuccess)
        {
            _ = await cacheRepository.Remove(CacheKeys.Usuario(carnet), CancellationToken.None);
            await audit.Log(
                AuditAccion.Eliminar,
                typeof(UsuarioEntity).Name,
                carnet,
                AuditChangeDetail.BuildDeleted(previousDto)
            );
        }

        return deleteResult;
    }

    private async Task<Result<UsuarioDto>?> Reject(
        UsuarioDto dto,
        UsuarioEntity existing,
        bool isAdmin,
        bool isLabAdmin,
        CancellationToken cancellationToken
    )
    {
        if (!isAdmin)
            UsuarioEdicion.PreserveTraceableFields(dto, existing);

        dto.Rol = dto.Rol?.Trim().ToLowerInvariant();
        var validation = await validator.ValidateAsync(dto, cancellationToken);

        if (!validation.IsValid)
            return validation.ToResult<UsuarioDto>();

        if (isLabAdmin && (ManagementRoles.Includes(existing.Rol) || ManagementRoles.Includes(dto.Rol)))
            return Result<UsuarioDto>.Forbidden();

        dto.Bloqueado = existing.Bloqueado;
        dto.MotivoBloqueo = existing.MotivoBloqueo;
        return await unicidad.ConflictoDeTelefono(dto.Telefono, existing.Carnet, cancellationToken);
    }

    private async Task<UsuarioDto> RecordUpdate(
        string carnet,
        UsuarioDto previous,
        UsuarioEntity existing,
        CancellationToken cancellationToken
    )
    {
        var resultDto = await carreras.ToDto(existing, cancellationToken);
        var auditDetail = AuditChangeDetail.Build(previous, resultDto);
        ProfileDocuments.Clear(resultDto);

        _ = await cacheRepository.Remove(CacheKeys.Usuario(carnet), cancellationToken);
        await audit.Log(AuditAccion.Editar, typeof(UsuarioEntity).Name, carnet, auditDetail);

        return resultDto;
    }
}
