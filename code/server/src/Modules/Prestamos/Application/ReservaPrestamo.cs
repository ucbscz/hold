using Ardalis.Result;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class ReservaPrestamo
{
    private const string GrupoInexistente = "Uno o más grupos de equipos no existen o no están disponibles";
    private const string SinUnidades = "No hay suficientes unidades disponibles en el horario seleccionado";

    private static readonly Dictionary<ConflictoReserva, string> Conflictos = new()
    {
        [ConflictoReserva.DisponibilidadCambiada] =
            "La disponibilidad cambió mientras se procesaba la reserva. Intente nuevamente.",
        [ConflictoReserva.Serializacion] = "Otra reserva modificó la disponibilidad. Intente nuevamente.",
    };

    private readonly IReservaPrestamoRepository _reservas;
    private readonly IDisponibilidadEquipos _disponibilidad;
    private readonly IPrestamoConsultas _consultas;
    private readonly ContractHtmlProcessor _contractHtml;
    private readonly SensitiveDataProtector _sensitiveData;

    public ReservaPrestamo(
        IReservaPrestamoRepository reservas,
        IDisponibilidadEquipos disponibilidad,
        IPrestamoConsultas consultas,
        ContractHtmlProcessor contractHtml,
        SensitiveDataProtector sensitiveData
    )
    {
        _reservas = reservas;
        _disponibilidad = disponibilidad;
        _consultas = consultas;
        _contractHtml = contractHtml;
        _sensitiveData = sensitiveData;
    }

    public async Task<Result<Prestamo>> Reservar(
        Prestamo prestamo,
        IReadOnlyCollection<int> groupIds,
        string? contractHtml,
        CancellationToken cancellationToken
    )
    {
        string? rechazo = null;
        var conflicto = await _reservas.Atomicamente(
            async () => (rechazo = await Intentar(prestamo, groupIds, contractHtml, cancellationToken)) == null,
            () => prestamo.Id,
            cancellationToken
        );

        if (conflicto.HasValue)
            return Result<Prestamo>.Error(Conflictos[conflicto.Value]);

        return rechazo == null ? Result<Prestamo>.Success(prestamo) : Result<Prestamo>.Error(rechazo);
    }

    private async Task<string?> Intentar(
        Prestamo prestamo,
        IReadOnlyCollection<int> groupIds,
        string? contractHtml,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var rechazo = await Rechazo(prestamo, groupIds, cancellationToken);

            if (rechazo == null)
                await Guardar(prestamo, groupIds, contractHtml, cancellationToken);

            return rechazo;
        }
        catch (ArgumentException exception)
        {
            return exception.Message;
        }
    }

    private async Task<string?> Rechazo(
        Prestamo prestamo,
        IReadOnlyCollection<int> groupIds,
        CancellationToken cancellationToken
    )
    {
        var requestedIds = groupIds.Distinct().ToArray();
        var limites = await _disponibilidad.GetLoanLimitsByGroups(requestedIds, cancellationToken);

        if (limites.Count != requestedIds.Length)
            return GrupoInexistente;

        var duracion = prestamo.FechaDevolucionEsperada - prestamo.FechaPrestamoEsperada;
        return LimiteDuracionPrestamo.Validar(limites.Values, duracion)
            ?? await RechazoPorDisponibilidad(prestamo, groupIds, cancellationToken);
    }

    private async Task<string?> RechazoPorDisponibilidad(
        Prestamo prestamo,
        IReadOnlyCollection<int> groupIds,
        CancellationToken cancellationToken
    )
    {
        var requiredByGroup = groupIds.GroupBy(id => id).ToDictionary(group => group.Key, group => group.Count());
        var disponible = await _disponibilidad.HasAvailableEquipos(
            requiredByGroup,
            prestamo.FechaPrestamoEsperada,
            prestamo.FechaDevolucionEsperada,
            cancellationToken
        );
        return disponible ? null : SinUnidades;
    }

    private async Task Guardar(
        Prestamo prestamo,
        IReadOnlyCollection<int> groupIds,
        string? contractHtml,
        CancellationToken cancellationToken
    )
    {
        await _reservas.Registrar(prestamo, groupIds, cancellationToken);

        if (string.IsNullOrWhiteSpace(contractHtml))
            return;

        var equipment = await _consultas.GetContractEquipment(prestamo.Id, cancellationToken);
        var protegido = _sensitiveData.Protect(_contractHtml.RenderEquipment(contractHtml, equipment));
        await _reservas.AdjuntarContrato(prestamo, protegido, cancellationToken);
    }
}
