using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public interface IEquipoRepository : IRepository<Equipo, EquipoDto>
{
    Task<int> GetMaxCodigoImt();

    Task<bool> ExistsByCodigoImt(int codigoImt, int? excludeId = null);

    Task<bool> ExistsByCodigoUcb(string codigoUcb, int? excludeId = null);

    Task<Equipo?> FindById(int id);

    Task RecalcGrupoStats(int idGrupoEquipo);

    Task<List<EquipoDto>> GetByGrupo(int grupoId);

    Task<List<EquipoDto>> GetByGavetero(int gaveteroId);

    Task<List<Equipo>> GetDesfasadosPorMantenimiento(
        IReadOnlyCollection<int> idsEnMantenimiento,
        CancellationToken cancellationToken
    );

    Task ActualizarEstados(IReadOnlyCollection<Equipo> equipos, CancellationToken cancellationToken);
}
