using Ardalis.Result;
using FluentValidation;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Usuarios.Infrastructure;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class UsuarioRegistroService
{
    private readonly UsuarioRepository _repository;
    private readonly UsuarioMapper _mapper;
    private readonly IValidator<UsuarioDto> _validator;
    private readonly AuditLogService _audit;
    private readonly UsuarioUnicidad _unicidad;
    private readonly UsuarioCarreras _carreras;
    private readonly ProfileDocumentProtector _documents;
    private readonly VerificacionCorreoService _emailVerification;
    private readonly CodigoExternoService _codigosExternos;

    public UsuarioRegistroService(
        UsuarioRepository repository,
        UsuarioMapper mapper,
        IValidator<UsuarioDto> validator,
        AuditLogService audit,
        UsuarioUnicidad unicidad,
        UsuarioCarreras carreras,
        ProfileDocumentProtector documents,
        VerificacionCorreoService emailVerification,
        CodigoExternoService codigosExternos
    )
    {
        _repository = repository;
        _mapper = mapper;
        _validator = validator;
        _audit = audit;
        _unicidad = unicidad;
        _carreras = carreras;
        _documents = documents;
        _emailVerification = emailVerification;
        _codigosExternos = codigosExternos;
    }

    public async Task<Result<UsuarioDto>> Registrar(
        UsuarioDto dto,
        bool puedeGestionar,
        bool isLabAdmin,
        CancellationToken cancellationToken
    )
    {
        if (!puedeGestionar && string.IsNullOrWhiteSpace(dto.CodigoExterno))
            return Result<UsuarioDto>.Unauthorized(
                "Verifica tu correo institucional para crear tu cuenta"
            );

        return await Create(dto, puedeGestionar, isLabAdmin, cancellationToken);
    }

    public async Task<Result<UsuarioDto>> Create(
        UsuarioDto dto,
        bool isAdmin = false,
        bool isLabAdmin = false,
        CancellationToken cancellationToken = default
    )
    {
        NormalizeIdentity(dto);
        var registroExterno = await GetRegistroExterno(dto.CodigoExterno, cancellationToken);

        if (!string.IsNullOrWhiteSpace(dto.CodigoExterno) && registroExterno == null)
            return Result<UsuarioDto>.Unauthorized("El registro con la cuenta institucional expiró o ya fue utilizado");

        ApplyRegistroExterno(dto, registroExterno);

        var rejection = RejectRegistration(dto, isAdmin, isLabAdmin);
        if (rejection != null)
            return rejection;

        dto.Bloqueado = false;
        dto.MotivoBloqueo = null;
        dto.EmailVerificado = isAdmin || registroExterno != null;

        await _carreras.Resolve(dto, cancellationToken);

        var validation = await _validator.ValidateAsync(dto, cancellationToken);

        if (!validation.IsValid)
            return validation.ToResult<UsuarioDto>();

        var deletedUser = await _repository.GetDeletedByCarnet(dto.Carnet!, cancellationToken);
        var conflict = await _unicidad.ConflictoAlRegistrar(dto, deletedUser, cancellationToken);
        if (conflict != null)
            return conflict;

        _documents.Protect(dto, null);
        var entity = deletedUser ?? _mapper.ToEntity(dto);

        if (deletedUser != null)
            Restore(entity, dto);

        entity.EmailVerificado = isAdmin || registroExterno != null;
        entity.IdentidadExternaId = registroExterno?.IdentidadExternaId;
        entity.TokenVerificacionHash = null;
        entity.TokenVerificacionExpira = null;
        entity.Contrasena = PasswordHashing.Hash(dto.Contrasena!);

        var result = await Persist(entity, deletedUser == null, cancellationToken);

        if (!result.IsSuccess || result.Value == null)
            return result;

        return await CompleteRegistration(result, entity, dto, registroExterno, isAdmin);
    }

    private static void NormalizeIdentity(UsuarioDto dto)
    {
        dto.Carnet = dto.Carnet?.Trim().ToUpperInvariant();
        dto.Rol = dto.Rol?.Trim().ToLowerInvariant();
        dto.Email = dto.Email?.Trim().ToLowerInvariant();
    }

    private async Task<CodigoAutenticacion?> GetRegistroExterno(
        string? codigo,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(codigo))
            return null;

        var registro = await _codigosExternos.Get(codigo, cancellationToken);
        return registro?.Tipo == TipoCodigoExterno.Registro ? registro : null;
    }

    private static void ApplyRegistroExterno(UsuarioDto dto, CodigoAutenticacion? registro)
    {
        if (registro == null)
            return;

        dto.Email = registro.Email;
        dto.Contrasena = $"Gg1!{AuthTokenGenerator.Create()}";
        dto.EmailVerificado = true;
    }

    private static Result<UsuarioDto>? RejectRegistration(UsuarioDto dto, bool isAdmin, bool isLabAdmin)
    {
        if (string.IsNullOrWhiteSpace(dto.Contrasena))
            return Result<UsuarioDto>.Error("Contraseña requerida");

        if (!isAdmin)
            dto.Rol = null;

        if (!isAdmin && dto.AceptaTerminos != true)
            return Result<UsuarioDto>.Error(
                "Debes aceptar los términos y condiciones para crear tu cuenta"
            );

        return isLabAdmin && ManagementRoles.Includes(dto.Rol) ? Result<UsuarioDto>.Forbidden() : null;
    }

    private void Restore(UsuarioEntity entity, UsuarioDto dto)
    {
        _mapper.Update(dto, entity);
        entity.EstadoEliminado = false;
        entity.Bloqueado = false;
        entity.MotivoBloqueo = null;
        entity.RefreshToken = null;
        entity.RefreshTokenExpiry = null;
        entity.ImagenPerfil = dto.ImagenPerfil;
        entity.ImagenFrenteCarnet = dto.ImagenFrenteCarnet;
        entity.ImagenAtrasCarnet = dto.ImagenAtrasCarnet;
        entity.ImagenFirma = dto.ImagenFirma;
    }

    private async Task<Result<UsuarioDto>> Persist(
        UsuarioEntity entity,
        bool isNew,
        CancellationToken cancellationToken
    )
    {
        if (isNew)
            return await _repository.Create(entity);

        await _repository.UpdateEntity(entity, cancellationToken: cancellationToken);
        return Result<UsuarioDto>.Success(_mapper.ToDto(entity));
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
            if (!await _codigosExternos.Consume(dto.CodigoExterno!, CancellationToken.None))
                return Result<UsuarioDto>.Conflict("El registro con la cuenta institucional ya fue utilizado");
        }
        else if (!isAdmin)
        {
            created.EmailVerificacionEnviada = await _emailVerification.Issue(
                entity,
                CancellationToken.None
            );
        }

        created.CarreraNombre = await _carreras.Nombre(entity.IdCarrera, CancellationToken.None);
        var auditDetail = AuditChangeDetail.BuildCreated(created);
        ProfileDocuments.Clear(created);
        await _audit.Log(AuditAccion.Crear, typeof(UsuarioEntity).Name, entity.Carnet, auditDetail);

        return result;
    }
}
