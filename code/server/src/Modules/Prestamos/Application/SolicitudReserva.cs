using Ardalis.Result;
using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class SolicitudReserva
{
    private readonly ElegibilidadReserva _elegibilidad;
    private readonly FirmaInstitucional _firma;
    private readonly ReservaPrestamo _reserva;
    private readonly IPrestamoConsultas _consultas;
    private readonly RegistroReserva _registro;

    public SolicitudReserva(
        ElegibilidadReserva elegibilidad,
        FirmaInstitucional firma,
        ReservaPrestamo reserva,
        IPrestamoConsultas consultas,
        RegistroReserva registro
    )
    {
        _elegibilidad = elegibilidad;
        _firma = firma;
        _reserva = reserva;
        _consultas = consultas;
        _registro = registro;
    }

    public async Task<Result<PrestamoDto>> Crear(
        Prestamo prestamo,
        PrestamoDto dto,
        CancellationToken cancellationToken
    )
    {
        var eligibility = await _elegibilidad.Evaluar(prestamo.Carnet!, cancellationToken);

        if (!eligibility.PuedeReservar)
            return Result<PrestamoDto>.Error(eligibility.Motivo!);

        Preparar(prestamo, dto);
        var contrato = await Firmar(dto.Contrato, cancellationToken);

        return contrato.IsSuccess
            ? await Reservar(prestamo, dto.GrupoEquipoId ?? [], contrato.Value, cancellationToken)
            : Result<PrestamoDto>.Invalid(contrato.ValidationErrors.ToList());
    }

    private static void Preparar(Prestamo prestamo, PrestamoDto dto)
    {
        prestamo.FechaSolicitud = dto.FechaSolicitud ?? DateTime.UtcNow;
        prestamo.FechaPrestamo = dto.FechaPrestamo ?? dto.FechaPrestamoEsperada;
        prestamo.FechaPrestamoEsperada = dto.FechaPrestamoEsperada!.Value;
        prestamo.FechaDevolucionEsperada = dto.FechaDevolucionEsperada!.Value;
        prestamo.EstadoPrestamo = EstadoPrestamo.Pendiente;
    }

    private async Task<Result<string?>> Firmar(string? contrato, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(contrato))
            return Result<string?>.Success(contrato);

        try
        {
            return Result<string?>.Success(await _firma.Aplicar(contrato, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return Result<string?>.Invalid(
                new ValidationError { Identifier = nameof(PrestamoDto.Contrato), ErrorMessage = exception.Message }
            );
        }
    }

    private async Task<Result<PrestamoDto>> Reservar(
        Prestamo prestamo,
        IReadOnlyCollection<int> groupIds,
        string? contrato,
        CancellationToken cancellationToken
    )
    {
        var reservado = await _reserva.Reservar(prestamo, groupIds, contrato, cancellationToken);

        if (!reservado.IsSuccess)
            return Result<PrestamoDto>.Error(reservado.Errors.FirstOrDefault() ?? "No se pudo crear la reserva");

        if (await _consultas.Get(prestamo.Id, cancellationToken) is not { } creado)
            return Result<PrestamoDto>.NotFound();

        await _registro.Registrar(prestamo, creado, cancellationToken);
        return Result<PrestamoDto>.Success(creado);
    }
}
