namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed record EquipoOcupado(
    int IdGrupoEquipo,
    int IdEquipo,
    DateTime FechaInicio,
    DateTime FechaFin
);

public interface ICarritoRepository
{
    Task<Dictionary<int, int>> GetCantidadesByGrupos(
        List<int> grupoIds,
        CancellationToken cancellationToken = default
    );

    Task<List<EquipoOcupado>> GetEquiposOcupadosEnRango(
        List<int> grupoIds,
        DateTime fechaInicio,
        DateTime fechaFin,
        CancellationToken cancellationToken = default
    );
}
