using System.ComponentModel.DataAnnotations.Schema;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Domain;

public class ComentarioEquipo : Entity
{
    private int _likes;
    private string _likedBy = string.Empty;

    public int IdGrupoEquipo { get; set; }
    public int? IdComentarioPadre { get; set; }
    public string CarnetUsuario { get; set; } = string.Empty;
    public string Contenido { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public int Likes { get => _likes; init => _likes = value; }
    public string LikedBy { get => _likedBy; init => _likedBy = value; }

    [ForeignKey("IdGrupoEquipo")]
    public GrupoEquipo? GrupoEquipo { get; set; }

    [ForeignKey("IdComentarioPadre")]
    public ComentarioEquipo? ComentarioPadre { get; set; }

    [ForeignKey("CarnetUsuario")]
    public Usuario? Usuario { get; set; }

    public void ToggleLike(string carnet)
    {
        var likedBy = LikesComentario.Parse(LikedBy);

        if (!likedBy.Add(carnet))
            likedBy.Remove(carnet);

        _likedBy = LikesComentario.Join(likedBy);
        _likes = likedBy.Count;
    }
}
