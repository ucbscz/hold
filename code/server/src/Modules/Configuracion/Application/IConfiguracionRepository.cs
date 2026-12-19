using UCB_Hold.Server.Modules.Configuracion.Domain;

namespace UCB_Hold.Server.Modules.Configuracion.Application;

public interface IConfiguracionRepository : IConfiguracionProvider
{
    Task Update(ConfiguracionSistema config, CancellationToken cancellationToken = default);
}
