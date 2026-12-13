using BCryptLib = BCrypt.Net.BCrypt;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public static class PasswordHashing
{
    private const int WorkFactor = 12;

    public static string Hash(string password) => BCryptLib.HashPassword(password, WorkFactor);
}
