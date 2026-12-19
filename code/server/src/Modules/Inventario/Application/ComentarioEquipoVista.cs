using UCB_Hold.Server.Modules.Inventario.Domain;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public static class ComentarioEquipoVista
{
    public static ComentarioEquipoDto ToDto(ComentarioEquipoRegistro registro, string currentCarnet, bool isAdmin) =>
        new()
        {
            Id = registro.Id,
            IdGrupoEquipo = registro.IdGrupoEquipo,
            IdComentarioPadre = registro.IdComentarioPadre,
            CarnetUsuario = registro.CarnetUsuario,
            NombreUsuario = registro.NombreUsuario,
            Contenido = registro.Contenido,
            FechaCreacion = registro.FechaCreacion,
            Likes = registro.Likes,
            LikedByCurrentUser = LikesComentario.Incluye(registro.LikedBy, currentCarnet),
            PuedeEliminar = PuedeEliminar(registro.CarnetUsuario, currentCarnet, isAdmin),
        };

    public static bool PuedeEliminar(string autor, string currentCarnet, bool isAdmin) =>
        isAdmin || string.Equals(autor, currentCarnet, StringComparison.OrdinalIgnoreCase);
}
