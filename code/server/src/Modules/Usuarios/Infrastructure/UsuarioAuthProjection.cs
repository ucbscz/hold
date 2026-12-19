using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Usuarios.Infrastructure;

internal static class UsuarioAuthProjection
{
    public static Task<UsuarioAuthData?> FirstActive(
        ApplicationDbContext dbContext,
        Expression<Func<Usuario, bool>> predicate,
        CancellationToken cancellationToken
    ) =>
        dbContext
            .Usuarios.AsNoTracking()
            .IgnoreQueryFilters()
            .Where(user => !user.EstadoEliminado)
            .Where(predicate)
            .Join(
                dbContext.Carreras.AsNoTracking().IgnoreQueryFilters().Where(career => !career.EstadoEliminado),
                user => user.IdCarrera,
                career => career.Id,
                (user, career) =>
                    new UsuarioAuthData(
                        user.Carnet,
                        user.Nombre,
                        user.ApellidoPaterno,
                        user.ApellidoMaterno,
                        user.Email,
                        user.Contrasena,
                        user.Rol,
                        user.Telefono,
                        user.TelefonoReferencia,
                        user.NombreReferencia,
                        user.EmailReferencia,
                        user.IdCarrera,
                        user.RefreshToken,
                        user.RefreshTokenExpiry,
                        user.EmailVerificado,
                        user.IdentidadExternaId,
                        user.Bloqueado,
                        user.MotivoBloqueo,
                        career.Nombre
                    )
            )
            .FirstOrDefaultAsync(cancellationToken);

    public static (Usuario? Usuario, string? CarreraNombre) ToUsuario(UsuarioAuthData? data) =>
        data == null ? (null, null) : (ToEntity(data), data.CarreraNombre);

    private static Usuario ToEntity(UsuarioAuthData data) =>
        new()
        {
            Carnet = data.Carnet,
            Nombre = data.Nombre,
            ApellidoPaterno = data.ApellidoPaterno ?? string.Empty,
            ApellidoMaterno = data.ApellidoMaterno ?? string.Empty,
            Email = data.Email,
            Contrasena = data.Contrasena,
            Rol = data.Rol,
            Telefono = data.Telefono ?? string.Empty,
            TelefonoReferencia = data.TelefonoReferencia,
            NombreReferencia = data.NombreReferencia,
            EmailReferencia = data.EmailReferencia,
            IdCarrera = data.IdCarrera,
            RefreshToken = data.RefreshToken,
            RefreshTokenExpiry = data.RefreshTokenExpiry,
            EmailVerificado = data.EmailVerificado,
            IdentidadExternaId = data.IdentidadExternaId,
            Bloqueado = data.Bloqueado,
            MotivoBloqueo = data.MotivoBloqueo,
        };

    internal sealed record UsuarioAuthData(
        string Carnet,
        string Nombre,
        string? ApellidoPaterno,
        string? ApellidoMaterno,
        string Email,
        string Contrasena,
        TipoUsuario Rol,
        string? Telefono,
        string? TelefonoReferencia,
        string? NombreReferencia,
        string? EmailReferencia,
        int IdCarrera,
        string? RefreshToken,
        DateTime? RefreshTokenExpiry,
        bool EmailVerificado,
        string? IdentidadExternaId,
        bool Bloqueado,
        string? MotivoBloqueo,
        string CarreraNombre
    );
}
