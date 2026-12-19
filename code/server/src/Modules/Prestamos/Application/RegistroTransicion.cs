using System.Globalization;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class RegistroTransicion(
    IPrestamoRepository repository,
    RetornoEquiposService retornos,
    IAuditLogger audit
)
{
    public async Task<RetornoEquipos?> Guardar(
        Prestamo loan,
        EstadoPrestamo state,
        string actor,
        string? observacion,
        PrestamoDto? body,
        CancellationToken cancellationToken
    )
    {
        var previous = Snapshot.Of(loan);
        loan.Transicionar(state, actor, observacion, DateTime.UtcNow);
        await repository.UpdateTracked(loan, cancellationToken);

        var retorno = state == EstadoPrestamo.Finalizado
            ? await retornos.Apply(loan.Id, observacion, body, previous.EstadoPrestamo, cancellationToken)
            : null;

        await audit.Log(
            TransicionPrestamo.AccionAuditoria(state),
            nameof(Prestamo),
            loan.Id.ToString(CultureInfo.InvariantCulture),
            retorno?.AuditDetail ?? AuditChangeDetail.Build(previous, Snapshot.Of(loan))
        );

        return retorno;
    }

    private sealed record Snapshot(
        EstadoPrestamo EstadoPrestamo,
        string? Observacion,
        string? MotivoRechazo,
        string? AutorizadoPor,
        string? EntregadoPor
    )
    {
        public static Snapshot Of(Prestamo loan) =>
            new(loan.EstadoPrestamo, loan.Observacion, loan.MotivoRechazo, loan.AutorizadoPor, loan.EntregadoPor);
    }
}
