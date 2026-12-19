namespace UCB_Hold.Server.Modules.Configuracion.Application;

public interface IConfiguracionConsultas
{
    Task<ConfiguracionDto> GetConfiguracion(CancellationToken cancellationToken = default);
}
