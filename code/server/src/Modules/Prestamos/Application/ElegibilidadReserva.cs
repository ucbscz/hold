using UCB_Hold.Server.Modules.Usuarios.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class ElegibilidadReserva(IPrestamoConsultas prestamos, IUsuarioConsultas usuarios)
{
    private const string PrestamoAtrasado =
        "Tiene un préstamo con devolución atrasada. Devuelva los equipos antes de realizar una nueva reserva.";

    public async Task<EstadoReservaDto> Evaluar(string carnet, CancellationToken cancellationToken)
    {
        if (await prestamos.HasAtrasadoPrestamo(carnet, cancellationToken))
            return Denegada(PrestamoAtrasado);

        if (!await usuarios.EstaBloqueado(carnet, cancellationToken))
            return new EstadoReservaDto { PuedeReservar = true };

        var motivo = await usuarios.GetMotivoBloqueo(carnet, cancellationToken);
        return Denegada(
            string.IsNullOrWhiteSpace(motivo)
                ? "Cuenta bloqueada para reservas."
                : $"Cuenta bloqueada para reservas: {motivo}"
        );
    }

    private static EstadoReservaDto Denegada(string motivo) =>
        new() { PuedeReservar = false, Motivo = motivo };
}
