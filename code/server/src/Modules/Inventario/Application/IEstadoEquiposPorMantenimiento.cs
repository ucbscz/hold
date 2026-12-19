namespace UCB_Hold.Server.Modules.Inventario.Application;

public interface IEstadoEquiposPorMantenimiento
{
    Task Sincronizar(IReadOnlyCollection<int> idsEnMantenimiento, CancellationToken cancellationToken);
}
