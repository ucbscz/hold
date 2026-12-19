using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public interface IAvisoDisponibilidadRepository
{
    Task Add(AvisoDisponibilidad aviso);

    Task<List<AvisoDisponibilidad>> GetPending();

    Task MarkAsNotified(IReadOnlyCollection<int> ids);
}
