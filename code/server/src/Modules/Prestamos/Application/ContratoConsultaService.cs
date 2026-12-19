using Ardalis.Result;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class ContratoConsultaService(
    IContratoRepository repository,
    IPrestamoConsultas prestamos,
    ContractHtmlProcessor contractHtml,
    SensitiveDataProtector sensitiveData
)
{
    public const string SinContrato = "Préstamo no encontrado o no tiene contrato";

    public async Task<Result<ContratoDto>> GetByPrestamoId(
        int prestamoId,
        string carnet,
        bool isAdmin,
        CancellationToken cancellationToken = default
    )
    {
        if (!isAdmin && !await repository.EsDelUsuario(prestamoId, carnet, cancellationToken))
            return Result<ContratoDto>.NotFound();

        if (await repository.GetContratoIdDePrestamo(prestamoId, cancellationToken) is not { } contratoId)
            return Result<ContratoDto>.Error(SinContrato);

        var contrato = await repository.Get(contratoId);

        return contrato.IsSuccess
            ? Result<ContratoDto>.Success(await Desproteger(contrato.Value, prestamoId, cancellationToken))
            : Result<ContratoDto>.Error("Contrato no encontrado");
    }

    private async Task<ContratoDto> Desproteger(ContratoDto dto, int prestamoId, CancellationToken cancellationToken)
    {
        dto.ContratoHtml = contractHtml.RenderEquipment(
            sensitiveData.Unprotect(dto.ContratoHtml ?? string.Empty),
            await prestamos.GetContractEquipment(prestamoId, cancellationToken)
        );
        return dto;
    }
}
