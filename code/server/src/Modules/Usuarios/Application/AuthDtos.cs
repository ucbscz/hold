using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class TokenDto
{
    public string Token { get; set; } = string.Empty;
}

public sealed class EmailDto
{
    public string Email { get; set; } = string.Empty;
}

public sealed class ResetPasswordDto
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string Contrasena { get; set; } = string.Empty;
}

public sealed class ExternalAuthDto
{
    public bool RequiereRegistro { get; set; }
    public string? CodigoRegistro { get; set; }
    public string? Email { get; set; }
    public string? Nombre { get; set; }
    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public LoginDto? Sesion { get; set; }

    public static ExternalAuthDto Registro(string codigo, CodigoAutenticacion registro) =>
        new()
        {
            RequiereRegistro = true,
            CodigoRegistro = codigo,
            Email = registro.Email,
            Nombre = registro.Nombre,
            ApellidoPaterno = registro.ApellidoPaterno,
            ApellidoMaterno = registro.ApellidoMaterno,
        };
}
