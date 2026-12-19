using System.Globalization;
using Ardalis.Result;
using FluentValidation;
using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public class PrestamoService : Service<PrestamoEntity, IPrestamoRepository, PrestamoDto>
{
    private readonly IAuditLogger _audit;
    private readonly IPrestamoConsultas _queries;
    private readonly SolicitudReserva _solicitudes;
    private readonly ElegibilidadReserva _elegibilidad;

    public PrestamoService(
        IPrestamoRepository repository,
        IMapper<PrestamoEntity, PrestamoDto> mapper,
        IValidator<PrestamoDto> validator,
        IAuditLogger audit,
        IPrestamoConsultas queries,
        SolicitudReserva solicitudes,
        ElegibilidadReserva elegibilidad
    )
        : base(repository, validator, mapper, audit)
    {
        _audit = audit;
        _queries = queries;
        _solicitudes = solicitudes;
        _elegibilidad = elegibilidad;
    }

    public override Task<Result<PrestamoDto>> Create(PrestamoDto dto) =>
        Create(dto, CancellationToken.None);

    public async Task<Result<PrestamoDto>> Create(PrestamoDto dto, CancellationToken cancellationToken)
    {
        var validation = await Validator.ValidateAsync(dto, cancellationToken);

        return validation.IsValid
            ? await _solicitudes.Crear(MapToEntity(dto), dto, cancellationToken)
            : validation.ToResult<PrestamoDto>();
    }

    public Task<Result<PrestamoDto>> CreateForUser(
        PrestamoDto dto,
        string carnet,
        CancellationToken cancellationToken = default
    )
    {
        dto.Id = null;
        dto.CarnetUsuario = carnet;
        dto.FechaSolicitud = null;
        dto.FechaPrestamo = null;
        dto.FechaDevolucion = null;
        dto.Observacion = null;
        dto.IdContrato = null;
        dto.Guardado = false;
        dto.AutorizadoPor = null;
        dto.EntregadoPor = null;
        dto.MotivoRechazo = null;
        return Create(dto, cancellationToken);
    }

    public async Task<Result<PrestamoDto>> UpdateObservation(int id, string? observation, CancellationToken token)
    {
        if (TransicionPrestamo.ObservacionInvalida(observation) is { } error)
            return Result<PrestamoDto>.Error(error);

        var loan = await Repository.FindById(id, token);
        if (loan == null)
            return Result<PrestamoDto>.NotFound();

        var previous = loan.Observacion;
        loan.Observacion = observation?.Trim();
        await Repository.UpdateTracked(loan, token);
        await _audit.Log(
            AuditAccion.Editar,
            typeof(PrestamoEntity).Name,
            id.ToString(CultureInfo.InvariantCulture),
            AuditChangeDetail.Build(new { Observacion = previous }, new { loan.Observacion })
        );
        return (await _queries.Get(id, token)).OrNotFound();
    }

    public async Task<Result<PrestamoDto>> SetSaved(
        int id,
        string carnet,
        bool saved,
        CancellationToken cancellationToken
    )
    {
        var loan = await Repository.FindById(id, cancellationToken);

        if (loan == null || !string.Equals(loan.Carnet, carnet, StringComparison.Ordinal))
            return Result<PrestamoDto>.NotFound();

        loan.Guardado = saved;
        await Repository.UpdateTracked(loan, cancellationToken);

        return (await _queries.Get(id, cancellationToken)).OrNotFound();
    }

    public async Task<Result<EstadoReservaDto>> GetReservationStatus(
        string carnet,
        CancellationToken cancellationToken = default
    ) => Result<EstadoReservaDto>.Success(await _elegibilidad.Evaluar(carnet, cancellationToken));
}
