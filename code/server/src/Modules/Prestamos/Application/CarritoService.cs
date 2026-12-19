using Ardalis.Result;
using UCB_Hold.Server.Modules.Configuracion.Application;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public class CarritoService
{
    private readonly HorarioReserva _horario;
    private readonly ICarritoRepository _repository;
    private readonly IDisponibilidadEquipos _disponibilidad;
    private readonly ILogger<CarritoService> _logger;
    private readonly IConfiguracionProvider _configuracionRepository;
    private readonly DisponibilidadCalendario _calendario;

    public CarritoService(
        ICarritoRepository repository,
        IDisponibilidadEquipos disponibilidad,
        ILogger<CarritoService> logger,
        HorarioReserva horario,
        IConfiguracionProvider configuracionRepository,
        DisponibilidadCalendario calendario
    )
    {
        _horario = horario;
        _repository = repository;
        _disponibilidad = disponibilidad;
        _logger = logger;
        _configuracionRepository = configuracionRepository;
        _calendario = calendario;
    }

    public async Task<Result<List<CarritoDto>>> GetDisponibilidad(
        CarritoDto request,
        CancellationToken cancellationToken = default
    )
    {
        if (request is not { FechaInicio: { } fechaInicio, FechaFin: { } fechaFin, ArrayIds.Count: > 0 })
        {
            _logger.InvalidAvailabilityRequest(request.FechaInicio, request.FechaFin, request.ArrayIds?.Count);
            return Result<List<CarritoDto>>.Success([]);
        }

        var groupIds = request.ArrayIds.Distinct().ToList();
        var rejection = await RejectRange(groupIds, fechaInicio, fechaFin, cancellationToken);

        return rejection != null
            ? Result<List<CarritoDto>>.Error(rejection)
            : Result<List<CarritoDto>>.Success(
                await CountAvailable(groupIds, fechaInicio, fechaFin, cancellationToken)
            );
    }

    public Task<Result<List<DisponibilidadDiaDto>>> GetDisponibilidadCalendario(
        DisponibilidadCalendarioDto request,
        CancellationToken cancellationToken = default
    ) => _calendario.Consultar(request, cancellationToken);

    private async Task<string?> RejectRange(
        List<int> groupIds,
        DateTime fechaInicio,
        DateTime fechaFin,
        CancellationToken cancellationToken
    )
    {
        if (groupIds.Count > DisponibilidadCalendario.MaxGroupsPerRequest)
            return $"No se pueden consultar más de {DisponibilidadCalendario.MaxGroupsPerRequest} grupos a la vez";

        if (fechaFin <= fechaInicio)
            return "La fecha y hora final debe ser posterior a la fecha y hora inicial";

        var config = await _configuracionRepository.GetConfiguracion(cancellationToken);
        if (fechaFin - fechaInicio < TimeSpan.FromMinutes(config.TiempoMinimoReservaMinutos))
            return $"La duracion minima de un prestamo es de {config.TiempoMinimoReservaMinutos} minutos";

        if (!_horario.EsValido(fechaInicio, fechaFin, config))
            return _horario.Mensaje;

        var limits = await _disponibilidad.GetLoanLimitsByGroups(groupIds, cancellationToken);
        return LimiteDuracionPrestamo.Validar(limits.Values, fechaFin - fechaInicio);
    }

    private async Task<List<CarritoDto>> CountAvailable(
        List<int> groupIds,
        DateTime fechaInicio,
        DateTime fechaFin,
        CancellationToken cancellationToken
    )
    {
        var cantidades = await _repository.GetCantidadesByGrupos(groupIds, cancellationToken);
        var unavailableByGroup = (
            await _repository.GetEquiposOcupadosEnRango(groupIds, fechaInicio, fechaFin, cancellationToken)
        )
            .GroupBy(item => item.IdGrupoEquipo)
            .ToDictionary(group => group.Key, group => group.Select(item => item.IdEquipo).Distinct().Count());

        return groupIds.ConvertAll(grupoId =>
        {
            var total = cantidades.GetValueOrDefault(grupoId);
            return new CarritoDto
            {
                Fecha = fechaInicio,
                IdGrupoEquipo = grupoId,
                CantidadDisponible = Math.Max(0, total - unavailableByGroup.GetValueOrDefault(grupoId)),
                TotalOperativo = total,
            };
        });
    }
}
