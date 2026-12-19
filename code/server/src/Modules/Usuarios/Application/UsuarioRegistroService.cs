using Ardalis.Result;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Modules.Auditoria.Application;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class UsuarioRegistroService(
    IUsuarioRepository repository,
    UsuarioMapper mapper,
    IAuditLogger audit,
    UsuarioRegistroSolicitud solicitud,
    UsuarioUnicidad unicidad,
    UsuarioCarreras carreras,
    ProfileDocumentProtector documents,
    VerificacionCorreoService emailVerification,
    CodigoExternoService codigosExternos
)
{
    public async Task<Result<UsuarioDto>> Registrar(
        UsuarioDto dto,
        bool puedeGestionar,
        bool isLabAdmin,
        CancellationToken cancellationToken
    )
    {
        if (!puedeGestionar && string.IsNullOrWhiteSpace(dto.CodigoExterno))
            return Result<UsuarioDto>.Unauthorized("Verifica tu correo institucional para crear tu cuenta");

        return await Create(dto, puedeGestionar, isLabAdmin, cancellationToken);
    }

    public async Task<Result<UsuarioDto>> Create(
        UsuarioDto dto,
        bool isAdmin = false,
        bool isLabAdmin = false,
        CancellationToken cancellationToken = default
    )
    {
        var registroExterno = await codigosExternos.GetRegistro(dto.CodigoExterno, cancellationToken);
        var rejection = await solicitud.Preparar(dto, registroExterno, isAdmin, isLabAdmin, cancellationToken);
        if (rejection != null)
            return rejection;

        var deletedUser = await repository.GetDeletedByCarnet(dto.Carnet!, cancellationToken);
        var conflict = await unicidad.ConflictoAlRegistrar(dto, deletedUser, cancellationToken);
        if (conflict != null)
            return conflict;

        var entity = BuildEntity(dto, deletedUser, registroExterno, isAdmin);
        var result = await Persist(entity, deletedUser == null, cancellationToken);

        if (!result.IsSuccess || result.Value == null)
            return result;

        return await CompleteRegistration(result, entity, dto, registroExterno, isAdmin);
    }

    private UsuarioEntity BuildEntity(
        UsuarioDto dto,
        UsuarioEntity? deletedUser,
        CodigoAutenticacion? registroExterno,
        bool isAdmin
    )
    {
        documents.Protect(dto, null);
        var entity = deletedUser == null ? mapper.ToEntity(dto) : Restore(deletedUser, dto);
        entity.EmailVerificado = isAdmin || registroExterno != null;
        entity.IdentidadExternaId = registroExterno?.IdentidadExternaId;
        entity.TokenVerificacionHash = null;
        entity.TokenVerificacionExpira = null;
        entity.Contrasena = PasswordHashing.Hash(dto.Contrasena!);
        return entity;
    }

    private UsuarioEntity Restore(UsuarioEntity entity, UsuarioDto dto)
    {
        mapper.Update(dto, entity);
        entity.Reactivar();
        entity.ImagenPerfil = dto.ImagenPerfil;
        entity.ImagenFrenteCarnet = dto.ImagenFrenteCarnet;
        entity.ImagenAtrasCarnet = dto.ImagenAtrasCarnet;
        entity.ImagenFirma = dto.ImagenFirma;
        return entity;
    }

    private async Task<Result<UsuarioDto>> Persist(
        UsuarioEntity entity,
        bool isNew,
        CancellationToken cancellationToken
    )
    {
        if (isNew)
        {
            await repository.Add(entity);
            return Result<UsuarioDto>.Created(mapper.ToDto(entity));
        }

        await repository.UpdateEntity(entity, cancellationToken: cancellationToken);
        return Result<UsuarioDto>.Success(mapper.ToDto(entity));
    }

    private async Task<Result<UsuarioDto>> CompleteRegistration(
        Result<UsuarioDto> result,
        UsuarioEntity entity,
        UsuarioDto dto,
        CodigoAutenticacion? registroExterno,
        bool isAdmin
    )
    {
        var created = result.Value!;

        if (registroExterno != null)
        {
            if (!await codigosExternos.Consume(dto.CodigoExterno!, CancellationToken.None))
                return Result<UsuarioDto>.Conflict("El registro con la cuenta institucional ya fue utilizado");
        }
        else if (!isAdmin)
        {
            created.EmailVerificacionEnviada = await emailVerification.Issue(entity, CancellationToken.None);
        }

        created.CarreraNombre = await carreras.Nombre(entity.IdCarrera, CancellationToken.None);
        var auditDetail = AuditChangeDetail.BuildCreated(created);
        ProfileDocuments.Clear(created);
        await audit.Log(AuditAccion.Crear, typeof(UsuarioEntity).Name, entity.Carnet, auditDetail);

        return result;
    }
}
