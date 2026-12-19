using Ardalis.Result;
using FluentValidation;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class UsuarioRegistroSolicitud(IValidator<UsuarioDto> validator, UsuarioCarreras carreras)
{
    public async Task<Result<UsuarioDto>?> Preparar(
        UsuarioDto dto,
        CodigoAutenticacion? registroExterno,
        bool isAdmin,
        bool isLabAdmin,
        CancellationToken cancellationToken
    )
    {
        NormalizeIdentity(dto);
        if (!string.IsNullOrWhiteSpace(dto.CodigoExterno) && registroExterno == null)
            return Result<UsuarioDto>.Unauthorized("El registro con la cuenta institucional expiró o ya fue utilizado");

        ApplyRegistroExterno(dto, registroExterno);
        var rejection = RejectRegistration(dto, isAdmin, isLabAdmin);
        if (rejection != null)
            return rejection;

        dto.Bloqueado = false;
        dto.MotivoBloqueo = null;
        dto.EmailVerificado = isAdmin || registroExterno != null;
        await carreras.Resolve(dto, cancellationToken);

        var validation = await validator.ValidateAsync(dto, cancellationToken);
        return validation.IsValid ? null : validation.ToResult<UsuarioDto>();
    }

    private static void NormalizeIdentity(UsuarioDto dto)
    {
        dto.Carnet = dto.Carnet?.Trim().ToUpperInvariant();
        dto.Rol = dto.Rol?.Trim().ToLowerInvariant();
        dto.Email = dto.Email?.Trim().ToLowerInvariant();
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
            return Result<UsuarioDto>.Error("Debes aceptar los términos y condiciones para crear tu cuenta");

        return isLabAdmin && ManagementRoles.Includes(dto.Rol) ? Result<UsuarioDto>.Forbidden() : null;
    }
}
