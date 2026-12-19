using System.Text.Json;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Prestamos.Application.State;
using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed record RetornoEquipos(string? AuditDetail, string? UserMessage, bool HasDamagedEquipment);

public sealed class RetornoEquiposService
{
    private readonly IPrestamoEstadoRepository _states;
    private readonly EquipmentLabels _labels;

    public RetornoEquiposService(IPrestamoEstadoRepository states, EquipmentLabels labels)
    {
        _states = states;
        _labels = labels;
    }

    public async Task<RetornoEquipos> Apply(
        int id,
        string? observacion,
        PrestamoDto? body,
        EstadoPrestamo previousState,
        CancellationToken cancellationToken
    )
    {
        if (body?.EquiposRetorno is not { Count: > 0 } equiposRetorno)
            return new RetornoEquipos(
                AuditChangeDetail.Build(
                    new { EstadoPrestamo = previousState },
                    new { EstadoPrestamo = EstadoPrestamo.Finalizado }
                ),
                null,
                false
            );

        var appliedReturns = await _states.ApplyEstadoEquipoRetorno(id, StatesByCodigoImt(equiposRetorno), cancellationToken);
        var affectedEquipment = appliedReturns
            .Where(equipment => equipment.EstadoEquipo != EstadoEquipo.Operativo)
            .ToList();
        var auditDetail = BuildAuditDetail(observacion, previousState, appliedReturns);

        return affectedEquipment.Count == 0
            ? new RetornoEquipos(auditDetail, null, false)
            : new RetornoEquipos(auditDetail, BuildUserMessage(affectedEquipment), true);
    }

    private static Dictionary<int, EstadoEquipo> StatesByCodigoImt(List<PrestamoDto> equiposRetorno)
    {
        var statesByCodigoImt = new Dictionary<int, EstadoEquipo>();

        foreach (var item in equiposRetorno)
            if (int.TryParse(item.CodigoImt, out var codigoImt))
                statesByCodigoImt[codigoImt] = EstadoEquipoNombre.Parse(item.EstadoEquipo);

        return statesByCodigoImt;
    }

    private static string BuildAuditDetail(
        string? observacion,
        EstadoPrestamo previousState,
        List<EquipoRetornado> appliedReturns
    ) =>
        JsonSerializer.Serialize(
            new
            {
                observacion,
                cambios = new[]
                {
                    new
                    {
                        campo = "Estado del préstamo",
                        protegido = false,
                        anterior = PrestamoState.ToText(previousState),
                        nuevo = PrestamoState.ToText(EstadoPrestamo.Finalizado),
                    },
                },
                equipos = appliedReturns.Select(appliedReturn => new
                {
                    codigo = appliedReturn.CodigoImt,
                    nombre = appliedReturn.NombreGrupoEquipo,
                    estado = EstadoEquipoNombre.ToName(appliedReturn.EstadoEquipo),
                }),
            }
        );

    private string BuildUserMessage(List<EquipoRetornado> affectedEquipment)
    {
        var inoperableEquipment = affectedEquipment
            .Where(equipment => equipment.EstadoEquipo == EstadoEquipo.Inoperativo)
            .ToList();
        var hasInoperable = inoperableEquipment.Count > 0;
        var selectedEquipment = hasInoperable ? inoperableEquipment : affectedEquipment;
        var equipmentNames = string.Join(
            ", ",
            selectedEquipment.Select(equipment =>
                $"{equipment.NombreGrupoEquipo ?? "Equipo"} {_labels.InternalCode(equipment.CodigoImt)}"
            )
        );
        var stateText = hasInoperable ? EstadoEquipoNombre.Inoperativo : "con observación";

        return selectedEquipment.Count == 1
            ? $"Se ha marcado {equipmentNames} como {stateText} en tu préstamo."
            : $"Se han marcado estos equipos como {stateText} en tu préstamo: {equipmentNames}.";
    }
}
