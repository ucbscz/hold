using System.Globalization;
using Ardalis.Result;
using FluentValidation;
using ContratoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Contrato;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public class ContratoService : Service<ContratoEntity, IContratoRepository, ContratoDto>
{
    private readonly IPrestamoRepository _prestamos;
    private readonly FirmaInstitucional _firma;
    private readonly IAuditLogger _audit;
    private readonly SensitiveDataProtector _sensitiveData;

    public ContratoService(
        IContratoRepository repository,
        IMapper<ContratoEntity, ContratoDto> mapper,
        IValidator<ContratoDto> validator,
        IPrestamoRepository prestamos,
        FirmaInstitucional firma,
        IAuditLogger audit,
        SensitiveDataProtector sensitiveData
    )
        : base(repository, validator, mapper, audit)
    {
        _prestamos = prestamos;
        _firma = firma;
        _audit = audit;
        _sensitiveData = sensitiveData;
    }

    public async Task<Result<ContratoDto>> CreateFromFile(
        int prestamoId,
        ArchivoContrato archivo,
        CancellationToken cancellationToken = default
    )
    {
        if (archivo.Rechazo() is { } rechazo)
            return Result<ContratoDto>.Invalid(new Ardalis.Result.ValidationError { Identifier = "archivo", ErrorMessage = rechazo });

        using var reader = new StreamReader(archivo.Contenido);
        return await CreateForPrestamo(prestamoId, await reader.ReadToEndAsync(cancellationToken), cancellationToken);
    }

    public async Task<Result<ContratoDto>> CreateForPrestamo(
        int prestamoId,
        string htmlContent,
        CancellationToken cancellationToken = default
    )
    {
        string sanitizedHtml;

        try
        {
            sanitizedHtml = await _firma.Aplicar(htmlContent, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            return Result<ContratoDto>.Error(exception.Message);
        }

        var validation = await Validator.ValidateAsync(new ContratoDto { ContratoHtml = sanitizedHtml }, cancellationToken);

        return validation.IsValid
            ? await Registrar(prestamoId, sanitizedHtml, cancellationToken)
            : validation.ToResult<ContratoDto>();
    }

    public override async Task<Result<object>> Delete(int prestamoId)
    {
        var loan = await _prestamos.FindById(prestamoId);

        if (loan?.IdContrato == null)
            return Result<object>.Error(ContratoConsultaService.SinContrato);

        if (!await Repository.DesvincularYEliminar(loan))
            return Result<object>.Error("Contrato no encontrado");

        await Audit(AuditAccion.EliminarContrato, prestamoId, "Contrato eliminado del préstamo");
        return Result<object>.Success(new { });
    }

    private async Task<Result<ContratoDto>> Registrar(int prestamoId, string html, CancellationToken cancellationToken)
    {
        var loan = await _prestamos.FindById(prestamoId, cancellationToken);

        if (loan == null)
            return Result<ContratoDto>.Error("Préstamo no existe");

        if (loan.IdContrato.HasValue)
            return Result<ContratoDto>.Error("Contrato ya existe para este préstamo");

        var result = await Repository.Create(new ContratoEntity { ContratoHtml = _sensitiveData.Protect(html) });

        if (!result.IsSuccess)
            return Result<ContratoDto>.Error(result.Errors.FirstOrDefault() ?? "Error al crear contrato");

        await Vincular(loan, result.Value.Id, cancellationToken);
        result.Value.ContratoHtml = html;
        return result;
    }

    private async Task Vincular(Prestamo loan, int? contractId, CancellationToken cancellationToken)
    {
        loan.IdContrato = contractId;
        await _prestamos.UpdateTracked(loan, cancellationToken);
        await Audit(AuditAccion.RegistrarContrato, loan.Id, "Contrato registrado para el préstamo");
    }

    private Task Audit(AuditAccion accion, int prestamoId, string detalle) =>
        _audit.Log(accion, nameof(Prestamo), prestamoId.ToString(CultureInfo.InvariantCulture), detalle);
}
