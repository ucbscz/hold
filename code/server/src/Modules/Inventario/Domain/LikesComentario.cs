namespace UCB_Hold.Server.Modules.Inventario.Domain;

public static class LikesComentario
{
    private const char Separador = ',';

    public static HashSet<string> Parse(string? likedBy) =>
        string.IsNullOrWhiteSpace(likedBy)
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : likedBy
                .Split(Separador, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static bool Incluye(string? likedBy, string carnet) =>
        !string.IsNullOrWhiteSpace(carnet) && Parse(likedBy).Contains(carnet);

    public static string Join(IEnumerable<string> carnets) =>
        string.Join(Separador, carnets.Order(StringComparer.OrdinalIgnoreCase));
}
