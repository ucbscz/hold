using UCB_Hold.Server.Modules.Inventario.Domain;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public interface IComentarioEquipoRepository
{
    Task<bool> GrupoExiste(int grupoId);

    Task<bool> ComentarioExiste(int comentarioId, int grupoId);

    Task<ComentarioEquipo?> GetComentario(int comentarioId, int grupoId);

    Task<List<ComentarioEquipoRegistro>> GetByGrupo(int grupoId);

    Task<ComentarioEquipoRegistro?> GetRegistro(int comentarioId);

    Task<List<ComentarioRelacion>> GetRelaciones(int grupoId);

    Task Add(ComentarioEquipo comentario);

    Task Save(ComentarioEquipo comentario);

    Task MarkDeleted(int grupoId, IReadOnlySet<int> ids);
}
