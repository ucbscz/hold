using Ardalis.Result;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public static class ResetPasswordRules
{
    private const int MinLength = 8;
    private const int MaxLength = 72;

    private static readonly (Func<string, bool> Breaks, string Message)[] Rules =
    [
        (password => string.IsNullOrWhiteSpace(password) || password.Length < MinLength,
            "La contraseña debe tener al menos 8 caracteres"),
        (password => password.Length > MaxLength, "La contraseña no puede superar 72 caracteres"),
        (password => !password.Any(char.IsUpper), "La contraseña debe tener al menos una mayúscula"),
        (password => !password.Any(char.IsDigit), "La contraseña debe tener al menos un número"),
        (password => password.All(char.IsLetterOrDigit), "La contraseña debe tener al menos un carácter especial"),
    ];

    public static Result<object>? Validate(string password)
    {
        var broken = Rules.FirstOrDefault(rule => rule.Breaks(password));
        return broken.Message == null
            ? null
            : Result<object>.Invalid(new ValidationError("Contrasena", broken.Message));
    }
}
