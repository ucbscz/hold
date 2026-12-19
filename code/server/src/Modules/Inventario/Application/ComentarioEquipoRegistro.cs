namespace UCB_Hold.Server.Modules.Inventario.Application;

public sealed class ComentarioEquipoRegistro
{
    public int Id { get; init; }
    public int IdGrupoEquipo { get; init; }
    public int? IdComentarioPadre { get; init; }
    public string CarnetUsuario { get; init; } = string.Empty;
    public string NombreUsuario { get; init; } = string.Empty;
    public string Contenido { get; init; } = string.Empty;
    public DateTime FechaCreacion { get; init; }
    public int Likes { get; init; }
    public string? LikedBy { get; init; }
}
