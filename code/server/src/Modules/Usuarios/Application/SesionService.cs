using System.Diagnostics.CodeAnalysis;
using Ardalis.Result;
using Microsoft.Extensions.Options;
using BCryptLib = BCrypt.Net.BCrypt;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class SesionService(
    IUsuarioSesionRepository sesiones,
    UsuarioMapper mapper,
    JwtService jwtService,
    IOptions<JwtSettings> jwtSettings
)
{
    private const int MaxRefreshTokenLength = 256;
    private const int MaxEmailLength = 255;
    private const int MaxPasswordLength = 72;
    private const string InvalidCredentials = "Credenciales inválidas";
    private static readonly string UnknownUserPasswordHash = PasswordHashing.Hash(AuthTokenGenerator.Create());
    private readonly JwtSettings _jwtSettings = jwtSettings.Value;

    public async Task<Result<LoginDto>> Login(
        string email,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        email = email.Trim().ToLowerInvariant();
        var rejection = RejectCredentials(email, password);
        if (rejection != null)
            return rejection;

        var (user, carreraNombre) = await sesiones.GetByEmailWithCarrera(email, cancellationToken);

        if (!PasswordMatches(user, password))
            return Result<LoginDto>.Unauthorized(InvalidCredentials);

        if (!user.EmailVerificado)
            return Result<LoginDto>.Unauthorized("Debes verificar tu correo antes de iniciar sesión");

        return Result<LoginDto>.Success(await Issue(user, carreraNombre, cancellationToken));
    }

    public async Task<LoginDto> Issue(
        UsuarioEntity user,
        string? carreraNombre,
        CancellationToken cancellationToken = default
    )
    {
        var dto = ToSessionUser(user, carreraNombre);
        var refreshToken = JwtService.GenerateRefreshToken();

        await sesiones.UpdateRefreshToken(
            user.Carnet!,
            JwtService.HashRefreshToken(refreshToken),
            RefreshTokenExpiry(),
            cancellationToken
        );

        return BuildSession(dto, refreshToken);
    }

    public async Task<Result<LoginDto>> Refresh(
        string refreshToken,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return Result<LoginDto>.Unauthorized("Refresh token requerido");

        if (refreshToken.Length > MaxRefreshTokenLength)
            return Result<LoginDto>.Unauthorized("Refresh token inválido");

        var refreshTokenHash = JwtService.HashRefreshToken(refreshToken);
        var (user, carreraNombre) = await sesiones.GetByRefreshTokenWithCarrera(refreshTokenHash, cancellationToken);

        if (user == null || user.RefreshTokenExpiry < DateTime.UtcNow)
            return Result<LoginDto>.Unauthorized("Refresh token inválido o expirado");

        var newRefreshToken = JwtService.GenerateRefreshToken();
        var rotated = await sesiones.RotateRefreshToken(
            user.Carnet!,
            refreshTokenHash,
            JwtService.HashRefreshToken(newRefreshToken),
            RefreshTokenExpiry(),
            cancellationToken
        );

        return rotated
            ? Result<LoginDto>.Success(BuildSession(ToSessionUser(user, carreraNombre), newRefreshToken))
            : Result<LoginDto>.Unauthorized("Refresh token inválido o ya utilizado");
    }

    public async Task Logout(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) || refreshToken.Length > MaxRefreshTokenLength)
            return;

        await sesiones.RevokeRefreshToken(JwtService.HashRefreshToken(refreshToken), cancellationToken);
    }

    private static Result<LoginDto>? RejectCredentials(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return Result<LoginDto>.Unauthorized("Credenciales requeridas");

        return email.Length > MaxEmailLength || password.Length > MaxPasswordLength
            ? Result<LoginDto>.Unauthorized(InvalidCredentials)
            : null;
    }

    private static bool PasswordMatches([NotNullWhen(true)] UsuarioEntity? user, string password)
    {
        var storedHash = string.IsNullOrWhiteSpace(user?.Contrasena) ? UnknownUserPasswordHash : user.Contrasena;
        var passwordValid = BCryptLib.Verify(password, storedHash);
        return user != null && passwordValid;
    }

    private UsuarioDto ToSessionUser(UsuarioEntity user, string? carreraNombre)
    {
        var dto = mapper.ToDto(user);
        dto.CarreraNombre = carreraNombre;
        ProfileDocuments.Clear(dto);
        return dto;
    }

    private LoginDto BuildSession(UsuarioDto dto, string refreshToken) =>
        new()
        {
            AccessToken = jwtService.GenerateAccessToken(dto),
            RefreshToken = refreshToken,
            Usuario = dto,
        };

    private DateTime RefreshTokenExpiry() => DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays);
}
