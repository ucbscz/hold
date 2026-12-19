namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class AuthSessionResponseDto
{
    public UsuarioDto Usuario { get; init; } = new();

    public static AuthSessionResponseDto From(LoginDto session) => new() { Usuario = session.Usuario };
}

public sealed class ExternalAuthResponseDto
{
    public bool RequiereRegistro { get; init; }
    public string? CodigoRegistro { get; init; }
    public string? Email { get; init; }
    public string? Nombre { get; init; }
    public string? ApellidoPaterno { get; init; }
    public string? ApellidoMaterno { get; init; }
    public AuthSessionResponseDto? Sesion { get; init; }

    public static ExternalAuthResponseDto From(ExternalAuthDto value) =>
        new()
        {
            RequiereRegistro = value.RequiereRegistro,
            CodigoRegistro = value.CodigoRegistro,
            Email = value.Email,
            Nombre = value.Nombre,
            ApellidoPaterno = value.ApellidoPaterno,
            ApellidoMaterno = value.ApellidoMaterno,
            Sesion = value.Sesion == null ? null : AuthSessionResponseDto.From(value.Sesion),
        };
}
