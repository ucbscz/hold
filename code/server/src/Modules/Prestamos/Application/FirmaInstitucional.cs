using UCB_Hold.Server.Modules.Configuracion.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class FirmaInstitucional(ContractHtmlProcessor contractHtml, IConfiguracionConsultas configuracion)
{
    public async Task<string> Aplicar(string contrato, CancellationToken cancellationToken) =>
        contractHtml.RenderInstitutionalSigner(contrato, await configuracion.GetConfiguracion(cancellationToken));
}
