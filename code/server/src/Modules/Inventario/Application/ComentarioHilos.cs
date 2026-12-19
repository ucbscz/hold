namespace UCB_Hold.Server.Modules.Inventario.Application;

public static class ComentarioHilos
{
    private const string OrdenAntiguos = "antiguos";
    private const string OrdenLikes = "likes";

    public static List<ComentarioEquipoDto> Build(List<ComentarioEquipoDto> comentarios, string? orden)
    {
        var respuestas = comentarios
            .Where(comentario => comentario.IdComentarioPadre.HasValue)
            .ToLookup(comentario => comentario.IdComentarioPadre!.Value);
        var principales = comentarios.Where(comentario => !comentario.IdComentarioPadre.HasValue).ToList();

        foreach (var comentario in principales)
            comentario.Respuestas = respuestas[comentario.Id].OrderBy(respuesta => respuesta.FechaCreacion).ToList();

        return Order(principales, orden);
    }

    private static List<ComentarioEquipoDto> Order(List<ComentarioEquipoDto> principales, string? orden) =>
        Normalize(orden) switch
        {
            OrdenLikes => principales
                .OrderByDescending(comentario => comentario.Likes)
                .ThenByDescending(comentario => comentario.FechaCreacion)
                .ToList(),
            OrdenAntiguos => principales.OrderBy(comentario => comentario.FechaCreacion).ToList(),
            _ => principales.OrderByDescending(comentario => comentario.FechaCreacion).ToList(),
        };

    private static string Normalize(string? orden) => orden?.Trim().ToLowerInvariant() ?? string.Empty;
}
