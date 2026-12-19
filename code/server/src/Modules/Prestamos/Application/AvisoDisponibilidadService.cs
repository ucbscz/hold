using System.Globalization;
using System.Text.Json;
using Ardalis.Result;
using UCB_Hold.Server.Modules.Configuracion.Application;
using UCB_Hold.Server.Modules.Configuracion.Domain;
using UCB_Hold.Server.Modules.Notificaciones.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public class AvisoDisponibilidadService
{
    private readonly HorarioReserva _horario;
    private readonly IAvisoDisponibilidadRepository _repository;
    private readonly IConfiguracionProvider _configRepo;
    private readonly IDisponibilidadEquipos _availability;
    private readonly INotificador _notifications;

    public AvisoDisponibilidadService(
        IAvisoDisponibilidadRepository repository,
        IConfiguracionProvider configRepo,
        HorarioReserva horario,
        IDisponibilidadEquipos availability,
        INotificador notifications
    )
    {
        _horario = horario;
        _repository = repository;
        _configRepo = configRepo;
        _availability = availability;
        _notifications = notifications;
    }

    public async Task<Result<object>> Create(string carnet, AvisoDisponibilidadDto dto)
    {
        if (dto is not { IdGrupoEquipo: > 0, Fecha: { } fecha })
            return Result<object>.Error("Grupo y fecha/hora requeridos");

        if (fecha <= DateTime.UtcNow)
            return Result<object>.Error("La fecha y hora del aviso debe ser futura");

        var config = await _configRepo.GetConfiguracion();
        if (!_horario.EsValido(fecha, MinimumEnd(fecha, config), config))
            return Result<object>.Error(_horario.Mensaje);

        await _repository.Add(new AvisoDisponibilidad
        {
            CarnetUsuario = carnet,
            IdGrupoEquipo = dto.IdGrupoEquipo.Value,
            Fecha = fecha,
            Cantidad = dto.Cantidad is > 0 ? dto.Cantidad.Value : 1,
            Notificado = false,
            FechaCreacion = DateTime.UtcNow,
        });

        return Result<object>.Success(null!);
    }

    public async Task NotifyAvailable(
        ConfiguracionSistema config,
        CancellationToken cancellationToken = default
    )
    {
        var available = new List<AvisoDisponibilidad>();
        var checkedSlots = new Dictionary<(int Grupo, DateTime Fecha), bool>();

        foreach (var watch in await _repository.GetPending())
            if (await IsAvailable(watch, config, checkedSlots, cancellationToken))
                available.Add(watch);

        if (available.Count == 0)
            return;

        await _notifications.CreateMany(available.Select(BuildNotification).ToList());
        await _repository.MarkAsNotified(available.Select(watch => watch.Id).ToList());
    }

    private async Task<bool> IsAvailable(
        AvisoDisponibilidad watch,
        ConfiguracionSistema config,
        Dictionary<(int Grupo, DateTime Fecha), bool> checkedSlots,
        CancellationToken cancellationToken
    )
    {
        var end = MinimumEnd(watch.Fecha, config);
        if (!_horario.EsValido(watch.Fecha, end, config))
            return false;

        var slot = (watch.IdGrupoEquipo, watch.Fecha);
        if (!checkedSlots.TryGetValue(slot, out var isAvailable))
            checkedSlots[slot] = isAvailable = await _availability.HasAvailableEquipo(
                watch.IdGrupoEquipo,
                watch.Fecha,
                end,
                cancellationToken
            );

        return isAvailable;
    }

    private static DateTime MinimumEnd(DateTime start, ConfiguracionSistema config) =>
        start.AddMinutes(config.TiempoMinimoReservaMinutos);

    private static NotificacionDto BuildNotification(AvisoDisponibilidad watch)
    {
        var fecha = watch.Fecha.ToString(NotificacionService.DateFormat, CultureInfo.InvariantCulture);
        return new NotificacionDto
        {
            CarnetUsuario = watch.CarnetUsuario,
            Tipo = nameof(TipoNotificacion.DisponibilidadLiberada),
            Titulo = "Disponibilidad liberada",
            Contenido = $"Un equipo que esperabas está disponible el {fecha}.",
            Detalle = JsonSerializer.Serialize(
                new
                {
                    emisor = NotificacionService.SystemEmitter,
                    grupoEquipoId = watch.IdGrupoEquipo,
                    fecha,
                }
            ),
        };
    }
}
