using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public class ComentarioEquipoRepository : IComentarioEquipoRepository
{
    private readonly ApplicationDbContext _db;

    public ComentarioEquipoRepository(ApplicationDbContext db) => _db = db;

    public async Task<bool> GrupoExiste(int grupoId) =>
        await _db.GruposEquipos.AsNoTracking().AnyAsync(grupo => grupo.Id == grupoId);

    public async Task<bool> ComentarioExiste(int comentarioId, int grupoId) =>
        await _db.ComentariosEquipos
            .AsNoTracking()
            .AnyAsync(comentario => comentario.Id == comentarioId && comentario.IdGrupoEquipo == grupoId);

    public async Task<ComentarioEquipo?> GetComentario(int comentarioId, int grupoId) =>
        await _db.ComentariosEquipos.FirstOrDefaultAsync(comentario =>
            comentario.Id == comentarioId && comentario.IdGrupoEquipo == grupoId
        );

    public async Task<List<ComentarioEquipoRegistro>> GetByGrupo(int grupoId) =>
        await QueryRegistros().Where(comentario => comentario.IdGrupoEquipo == grupoId).ToListAsync();

    public async Task<ComentarioEquipoRegistro?> GetRegistro(int comentarioId) =>
        await QueryRegistros().FirstOrDefaultAsync(comentario => comentario.Id == comentarioId);

    public async Task<List<ComentarioRelacion>> GetRelaciones(int grupoId) =>
        await _db.ComentariosEquipos
            .AsNoTracking()
            .Where(comentario => comentario.IdGrupoEquipo == grupoId)
            .Select(comentario => new ComentarioRelacion(comentario.Id, comentario.IdComentarioPadre))
            .ToListAsync();

    public async Task Add(ComentarioEquipo comentario)
    {
        _db.ComentariosEquipos.Add(comentario);
        await _db.SaveChangesAsync();
    }

    public async Task Save(ComentarioEquipo comentario)
    {
        _db.ComentariosEquipos.Update(comentario);
        await _db.SaveChangesAsync();
    }

    public async Task MarkDeleted(int grupoId, IReadOnlySet<int> ids)
    {
        var comentarios = await _db.ComentariosEquipos
            .Where(comentario => comentario.IdGrupoEquipo == grupoId && ids.Contains(comentario.Id))
            .ToListAsync();

        foreach (var comentario in comentarios)
            comentario.EstadoEliminado = true;

        await _db.SaveChangesAsync();
    }

    private IQueryable<ComentarioEquipoRegistro> QueryRegistros() =>
        from comentario in _db.ComentariosEquipos.AsNoTracking()
        join usuario in _db.Usuarios.AsNoTracking()
            on comentario.CarnetUsuario equals usuario.Carnet
        where !comentario.EstadoEliminado
        select new ComentarioEquipoRegistro
        {
            Id = comentario.Id,
            IdGrupoEquipo = comentario.IdGrupoEquipo,
            IdComentarioPadre = comentario.IdComentarioPadre,
            CarnetUsuario = comentario.CarnetUsuario,
            NombreUsuario = (usuario.Nombre + " " + usuario.ApellidoPaterno).Trim(),
            Contenido = comentario.Contenido,
            FechaCreacion = comentario.FechaCreacion,
            Likes = comentario.Likes,
            LikedBy = comentario.LikedBy,
        };
}
