using UCB_Hold.Server.Modules.Inventario.Application;

namespace UCB_Hold.Server.Modules.Mantenimientos.Application;

public sealed class EstadoMantenimientoService
{
    private readonly IMantenimientoRepository _repository;
    private readonly IEstadoEquiposPorMantenimiento _estados;

    public EstadoMantenimientoService(IMantenimientoRepository repository, IEstadoEquiposPorMantenimiento estados)
    {
        _repository = repository;
        _estados = estados;
    }

    public async Task Execute(CancellationToken cancellationToken)
    {
        var enMantenimiento = await _repository.EquiposEnMantenimiento(DateTime.UtcNow, cancellationToken);
        await _estados.Sincronizar(enMantenimiento, cancellationToken);
    }
}
