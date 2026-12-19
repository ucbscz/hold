using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Usuarios.Infrastructure;

public sealed class UsuariosHabilitadosRepository(ApplicationDbContext db) : IUsuariosHabilitados
{
    public Task<UsuarioNombre?> FindHabilitado(
        string carnet,
        CancellationToken cancellationToken = default
    ) => First(Habilitados().Where(u => u.Carnet == carnet), cancellationToken);

    public Task<UsuarioNombre?> FirstAdministradorHabilitado(
        CancellationToken cancellationToken = default
    ) => First(Habilitados().Where(u => u.Rol == TipoUsuario.Administrador), cancellationToken);

    [SuppressMessage("Globalization", "CA1304", Justification = SqlTranslation.Justification)]
    [SuppressMessage("Globalization", "CA1311", Justification = SqlTranslation.Justification)]
    public Task<List<UsuarioNombre>> BuscarHabilitados(
        IReadOnlyCollection<string> terminos,
        int limite,
        CancellationToken cancellationToken = default
    )
    {
        var query = Habilitados();
        foreach (var termino in terminos)
            query = query.Where(u => (u.Nombre + " " + u.ApellidoPaterno + " " + u.ApellidoMaterno)
                .ToLower().Contains(termino));

        return query.OrderBy(u => u.Nombre).ThenBy(u => u.ApellidoPaterno).ThenBy(u => u.Carnet)
            .Take(limite)
            .Select(u => new UsuarioNombre(u.Carnet, u.Nombre, u.ApellidoPaterno, u.ApellidoMaterno))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Usuario> Habilitados() => db.Usuarios.AsNoTracking().Where(u => !u.Bloqueado);

    private static Task<UsuarioNombre?> First(
        IQueryable<Usuario> query,
        CancellationToken cancellationToken
    ) =>
        query
            .OrderBy(u => u.Carnet)
            .Select(u => new UsuarioNombre(u.Carnet, u.Nombre, u.ApellidoPaterno, u.ApellidoMaterno))
            .FirstOrDefaultAsync(cancellationToken);
}
