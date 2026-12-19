using System.Globalization;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public sealed class EstadoEquiposPorMantenimiento(
    IEquipoRepository repository,
    IAuditLogger audit,
    EquipmentLabels labels
) : IEstadoEquiposPorMantenimiento
{
    public async Task Sincronizar(IReadOnlyCollection<int> idsEnMantenimiento, CancellationToken cancellationToken)
    {
        var desfasados = await repository.GetDesfasadosPorMantenimiento(idsEnMantenimiento, cancellationToken);

        if (desfasados.Count == 0)
            return;

        foreach (var equipo in desfasados)
            equipo.SincronizarConMantenimiento(idsEnMantenimiento.Contains(equipo.Id));

        await repository.ActualizarEstados(desfasados, cancellationToken);
        await audit.LogMany(desfasados.Select(ToAuditEntry).ToList());
    }

    private AuditEntry ToAuditEntry(Equipo equipo) =>
        new(
            AuditAccion.Editar,
            nameof(Equipo),
            equipo.Id.ToString(CultureInfo.InvariantCulture),
            equipo.EstadoEquipo == EstadoEquipo.EnMantenimiento
                ? $"Equipo {labels.InternalCode(equipo.CodigoImt)} ingresó automáticamente a mantenimiento"
                : $"Equipo {labels.InternalCode(equipo.CodigoImt)} finalizó su mantenimiento y volvió a operativo"
        );
}
