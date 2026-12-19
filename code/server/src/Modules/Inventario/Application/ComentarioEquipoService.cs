using System.Globalization;
using Ardalis.Result;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class ComentarioEquipoService
{
    private const int MaxContenidoLength = 1024;
    private const string UsuarioRequerido = "Usuario requerido";

    private readonly IComentarioEquipoRepository _repository;
    private readonly IAuditLogger _audit;

    public ComentarioEquipoService(IComentarioEquipoRepository repository, IAuditLogger audit)
    {
        _repository = repository;
        _audit = audit;
    }

    public async Task<Result<List<ComentarioEquipoDto>>> GetByGrupo(
        int grupoId,
        string? orden,
        string currentCarnet,
        bool isAdmin
    )
    {
        if (!await _repository.GrupoExiste(grupoId))
            return Result<List<ComentarioEquipoDto>>.NotFound();

        var comentarios = (await _repository.GetByGrupo(grupoId))
            .Select(registro => ComentarioEquipoVista.ToDto(registro, currentCarnet, isAdmin))
            .ToList();

        return Result<List<ComentarioEquipoDto>>.Success(ComentarioHilos.Build(comentarios, orden));
    }

    public async Task<Result<ComentarioEquipoDto>> Create(int grupoId, string carnet, CrearComentarioEquipoDto? dto)
    {
        var contenido = dto?.Contenido?.Trim() ?? string.Empty;
        var error = InvalidContent(carnet, contenido);

        if (error != null)
            return Result<ComentarioEquipoDto>.Error(error);
        if (!await TargetExists(grupoId, dto?.IdComentarioPadre))
            return Result<ComentarioEquipoDto>.NotFound();

        var comentario = new ComentarioEquipo
        {
            IdGrupoEquipo = grupoId,
            IdComentarioPadre = dto?.IdComentarioPadre,
            CarnetUsuario = carnet,
            Contenido = contenido,
            FechaCreacion = DateTime.UtcNow,
        };
        await _repository.Add(comentario);

        return Result<ComentarioEquipoDto>.Created((await Find(comentario.Id, carnet, false))!);
    }

    public async Task<Result<ComentarioEquipoDto>> ToggleLike(int grupoId, int comentarioId, string carnet, bool isAdmin)
    {
        if (string.IsNullOrWhiteSpace(carnet))
            return Result<ComentarioEquipoDto>.Unauthorized(UsuarioRequerido);

        var comentario = await _repository.GetComentario(comentarioId, grupoId);

        if (comentario is null)
            return Result<ComentarioEquipoDto>.NotFound();

        comentario.ToggleLike(carnet);
        await _repository.Save(comentario);

        var updated = await Find(comentarioId, carnet, isAdmin);
        return updated is null ? Result<ComentarioEquipoDto>.NotFound() : Result<ComentarioEquipoDto>.Success(updated);
    }

    public async Task<Result<object>> Delete(int grupoId, int comentarioId, string carnet, bool isAdmin)
    {
        if (string.IsNullOrWhiteSpace(carnet))
            return Result<object>.Unauthorized(UsuarioRequerido);

        var comentario = await _repository.GetComentario(comentarioId, grupoId);

        if (comentario is null)
            return Result<object>.NotFound();
        if (!ComentarioEquipoVista.PuedeEliminar(comentario.CarnetUsuario, carnet, isAdmin))
            return Result<object>.Forbidden();

        var ids = ComentarioArbol.Subarbol(await _repository.GetRelaciones(grupoId), comentarioId);
        await _repository.MarkDeleted(grupoId, ids);
        await _audit.Log(
            AuditAccion.EliminarComentario,
            "GrupoEquipo",
            grupoId.ToString(CultureInfo.InvariantCulture),
            $"Comentario {comentarioId} eliminado. Autor: {comentario.CarnetUsuario}"
        );

        return Result<object>.Success(null!);
    }

    private async Task<ComentarioEquipoDto?> Find(int comentarioId, string carnet, bool isAdmin)
    {
        var registro = await _repository.GetRegistro(comentarioId);
        return registro is null ? null : ComentarioEquipoVista.ToDto(registro, carnet, isAdmin);
    }

    private async Task<bool> TargetExists(int grupoId, int? idComentarioPadre) =>
        await _repository.GrupoExiste(grupoId)
        && (idComentarioPadre is not int padreId || await _repository.ComentarioExiste(padreId, grupoId));

    private static string? InvalidContent(string carnet, string contenido)
    {
        if (string.IsNullOrWhiteSpace(carnet))
            return UsuarioRequerido;
        if (string.IsNullOrWhiteSpace(contenido))
            return "Comentario requerido";
        return contenido.Length > MaxContenidoLength ? "Comentario máximo 1024 caracteres" : null;
    }
}
