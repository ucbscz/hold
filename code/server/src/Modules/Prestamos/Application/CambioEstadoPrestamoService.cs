using Ardalis.Result;
using UCB_Hold.Server.Modules.Prestamos.Application.State;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class CambioEstadoPrestamoService
{
    private readonly IPrestamoRepository _repository;
    private readonly IPrestamoConsultas _queries;
    private readonly IDisponibilidadEquipos _availability;
    private readonly NombresUsuario _nombres;
    private readonly RegistroTransicion _registro;
    private readonly NotificacionPrestamoService _notificaciones;
    private readonly TrasTransicionPrestamo _efectos;

    public CambioEstadoPrestamoService(
        IPrestamoRepository repository,
        IPrestamoConsultas queries,
        IDisponibilidadEquipos availability,
        NombresUsuario nombres,
        RegistroTransicion registro,
        NotificacionPrestamoService notificaciones,
        TrasTransicionPrestamo efectos
    )
    {
        _repository = repository;
        _queries = queries;
        _availability = availability;
        _nombres = nombres;
        _registro = registro;
        _notificaciones = notificaciones;
        _efectos = efectos;
    }

    public async Task<Result<PrestamoDto>> ChangeStatus(
        int id,
        PrestamoDto request,
        string carnet,
        bool puedeGestionar,
        CancellationToken cancellationToken
    )
    {
        if (puedeGestionar)
            return await UpdateStatus(
                id,
                request.EstadoPrestamo ?? string.Empty,
                request.Observacion,
                request,
                carnet,
                cancellationToken
            );

        return PrestamoState.Parse(request.EstadoPrestamo) == EstadoPrestamo.Cancelado
            ? await CancelForUser(id, carnet, cancellationToken)
            : Result<PrestamoDto>.Forbidden();
    }

    public async Task<Result<PrestamoDto>> CancelForUser(int id, string carnet, CancellationToken cancellationToken)
    {
        var loan = await _repository.FindById(id, cancellationToken);
        if (loan == null || loan.Carnet != carnet)
            return Result<PrestamoDto>.NotFound();
        if (loan.EstadoPrestamo != EstadoPrestamo.Pendiente && loan.EstadoPrestamo != EstadoPrestamo.Aprobado)
            return Result<PrestamoDto>.Error("Solo puedes cancelar préstamos pendientes o aprobados");
        return await UpdateStatus(
            id,
            PrestamoState.ToText(EstadoPrestamo.Cancelado),
            actorCarnet: carnet,
            cancellationToken: cancellationToken
        );
    }

    public async Task<Result<PrestamoDto>> UpdateStatus(
        int id,
        string newStatus,
        string? observacion = null,
        PrestamoDto? body = null,
        string? actorCarnet = null,
        CancellationToken cancellationToken = default
    )
    {
        var loan = await _repository.FindById(id, cancellationToken);

        if (loan == null)
            return Result<PrestamoDto>.NotFound();

        if (PrestamoState.Parse(newStatus) is not { } state)
            return Result<PrestamoDto>.Error($"Estado '{newStatus}' no reconocido");

        if (TransicionPrestamo.Rechazo(loan, state, newStatus, observacion) is { } rechazo)
            return Result<PrestamoDto>.Error(rechazo);

        var actor = await Actor(actorCarnet, cancellationToken);

        if (state == EstadoPrestamo.Aprobado && !await _availability.AssignEquiposOnApproval(id, actor, cancellationToken))
            return Result<PrestamoDto>.Error(
                "No se puede aprobar: no hay equipos disponibles para uno o más grupos en las fechas solicitadas"
            );

        var retorno = await _registro.Guardar(loan, state, actor, observacion, body, cancellationToken);
        await _notificaciones.NotifyStatusChange(id, loan.Carnet!, state, observacion, retorno, actor);
        await _efectos.Aplicar(loan.Carnet!, state, cancellationToken);

        return (await _queries.Get(id, cancellationToken)).OrNotFound();
    }

    private async Task<string> Actor(string? actorCarnet, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(actorCarnet)
            ? SystemActor.Nombre
            : await _nombres.Mostrar(actorCarnet, cancellationToken);
}
