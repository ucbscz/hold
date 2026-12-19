using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Notificaciones.Application;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Usuarios.Infrastructure;

public sealed class UsuarioReadRepository
    : IUsuarioConsultas,
        IAuditActorDirectory,
        IDestinatariosAdministradores
{
    private readonly ApplicationDbContext _dbContext;

    public UsuarioReadRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public async Task<Result<List<UsuarioDto>>> GetAll(
        CancellationToken cancellationToken = default
    ) => await GetPage(1, Paginacion.MaxPageSize, cancellationToken);

    public async Task<Result<List<UsuarioDto>>> GetPage(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default
    )
    {
        var (skip, take) = Paginacion.Rango(page, pageSize);
        var users = _dbContext
            .Usuarios.AsNoTracking()
            .OrderBy(user => user.Carnet)
            .Skip(skip)
            .Take(take);
        var dtos = await users
            .Join(
                _dbContext.Carreras,
                user => user.IdCarrera,
                career => career.Id,
                (user, career) => new UsuarioDto
                {
                    Carnet = user.Carnet,
                    Nombre = user.Nombre,
                    ApellidoPaterno = user.ApellidoPaterno,
                    ApellidoMaterno = user.ApellidoMaterno,
                    Rol = user.Rol.ToString().ToLowerInvariant(),
                    Email = user.Email,
                    CarreraNombre = career.Nombre,
                    IdCarrera = user.IdCarrera,
                    Telefono = user.Telefono,
                    TelefonoReferencia = user.TelefonoReferencia,
                    NombreReferencia = user.NombreReferencia,
                    EmailReferencia = user.EmailReferencia,
                    Bloqueado = user.Bloqueado,
                    MotivoBloqueo = user.MotivoBloqueo,
                }
            )
            .ToListAsync(cancellationToken);

        return Result<List<UsuarioDto>>.Success(dtos);
    }

    public async Task<string?> GetDisplayName(
        string carnet,
        CancellationToken cancellationToken = default
    )
    {
        var user = await _dbContext
            .Usuarios.AsNoTracking()
            .Where(item => item.Carnet == carnet && !item.EstadoEliminado)
            .Select(item => new
            {
                item.Nombre,
                item.ApellidoPaterno,
                item.ApellidoMaterno,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
            return null;

        return string.Join(
            " ",
            new[] { user.Nombre, user.ApellidoPaterno, user.ApellidoMaterno }.Where(part =>
                !string.IsNullOrWhiteSpace(part)
            )
        );
    }

    public Task<List<string>> GetAdminCarnets(CancellationToken cancellationToken = default) =>
        _dbContext
            .Usuarios.AsNoTracking()
            .Where(user =>
                user.Rol == TipoUsuario.Administrador
                || user.Rol == TipoUsuario.Administrador_Laboratorio
            )
            .Select(user => user.Carnet)
            .ToListAsync(cancellationToken);

    public Task<bool> EsAdministradorLaboratorioHabilitado(
        string carnet,
        CancellationToken cancellationToken = default
    ) =>
        _dbContext.Usuarios.AnyAsync(
            user => user.Carnet == carnet && user.Rol == TipoUsuario.Administrador_Laboratorio && !user.Bloqueado,
            cancellationToken
        );

    public Task<List<string>> GetUnblockedCarnets(
        IReadOnlyCollection<string> carnets,
        CancellationToken cancellationToken = default
    ) => _dbContext
        .Usuarios.AsNoTracking()
        .Where(user => carnets.Contains(user.Carnet) && !user.Bloqueado)
        .Select(user => user.Carnet)
        .ToListAsync(cancellationToken);

    public Task<bool> ExisteActivo(string carnet, CancellationToken cancellationToken = default) =>
        _dbContext.Usuarios.AnyAsync(user => user.Carnet == carnet && !user.EstadoEliminado, cancellationToken);

    public Task<bool> EstaBloqueado(string carnet, CancellationToken cancellationToken = default) =>
        _dbContext.Usuarios.AnyAsync(user => user.Carnet == carnet && user.Bloqueado, cancellationToken);

    public Task<string?> GetMotivoBloqueo(string carnet, CancellationToken cancellationToken = default) =>
        _dbContext.Usuarios
            .Where(user => user.Carnet == carnet)
            .Select(user => user.MotivoBloqueo)
            .FirstOrDefaultAsync(cancellationToken);
}
