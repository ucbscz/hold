using Ardalis.Result;
using ValidationError = Ardalis.Result.ValidationError;
using FluentValidation;
using UCB_Hold.Server.Modules.Configuracion.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Modules.Configuracion.Application;

public class ConfiguracionService : IConfiguracionConsultas
{
    private const int MaxBusquedaResponsables = 100;

    private readonly IConfiguracionRepository _repository;
    private readonly ResponsablesConfiguracion _responsables;
    private readonly IValidator<ConfiguracionDto> _validator;
    private readonly ConfiguracionMapper _mapper;
    private readonly SensitiveDataProtector _sensitiveData;

    public ConfiguracionService(
        IConfiguracionRepository repository,
        ResponsablesConfiguracion responsables,
        IValidator<ConfiguracionDto> validator,
        ConfiguracionMapper mapper,
        SensitiveDataProtector sensitiveData)
    {
        _repository = repository;
        _responsables = responsables;
        _validator = validator;
        _mapper = mapper;
        _sensitiveData = sensitiveData;
    }

    public async Task<ConfiguracionDto> GetConfiguracion(
        CancellationToken cancellationToken = default
    )
    {
        var config = await _repository.GetConfiguracion(cancellationToken);
        var responsable = await _responsables.Find(config.CarnetJefeCarrera, cancellationToken);
        var dto = _mapper.ToDto(config);
        dto.CarnetJefeCarrera = responsable?.Carnet;
        dto.NombreJefeCarrera = responsable?.Nombre ?? string.Empty;
        dto.FirmaJefeCarreraBase64 = responsable != null && responsable.Nombre == config.NombreJefeCarrera
            ? _sensitiveData.Unprotect(config.FirmaJefeCarreraBase64)
            : string.Empty;
        return dto;
    }

    public async Task<Result<ConfiguracionDto>> UpdateConfiguracion(
        ConfiguracionDto dto,
        CancellationToken cancellationToken = default
    )
    {
        var responsable = await _responsables.Find(dto.CarnetJefeCarrera, cancellationToken);
        if (responsable == null)
            return Invalid(nameof(dto.CarnetJefeCarrera), "Selecciona un usuario activo como jefe de carrera.");
        dto.CarnetJefeCarrera = responsable.Carnet;
        dto.NombreJefeCarrera = responsable.Nombre;
        var validationResult = await _validator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
            return validationResult.ToResult<ConfiguracionDto>();

        var config = await _repository.GetConfiguracion(cancellationToken);
        if (RequiereNuevaFirma(config, dto))
            return Invalid(nameof(dto.FirmaJefeCarreraBase64), "Registra la firma del nuevo jefe de carrera.");

        return Result<ConfiguracionDto>.Success(await Save(config, dto, cancellationToken));
    }

    public async Task<Result<List<ResponsableConfiguracionDto>>> BuscarResponsables(
        string? buscar, CancellationToken cancellationToken)
    {
        if (buscar?.Length > MaxBusquedaResponsables)
            return Result<List<ResponsableConfiguracionDto>>.Invalid(
                new ValidationError
                {
                    Identifier = nameof(buscar),
                    ErrorMessage = $"La búsqueda no puede superar {MaxBusquedaResponsables} caracteres.",
                }
            );

        return await _responsables.Buscar(buscar, cancellationToken);
    }

    private bool RequiereNuevaFirma(ConfiguracionSistema config, ConfiguracionDto dto) =>
        config.CarnetJefeCarrera != dto.CarnetJefeCarrera
        && (config.CarnetJefeCarrera != null || config.NombreJefeCarrera != dto.NombreJefeCarrera)
        && _sensitiveData.Unprotect(config.FirmaJefeCarreraBase64) == dto.FirmaJefeCarreraBase64;

    private async Task<ConfiguracionDto> Save(
        ConfiguracionSistema config,
        ConfiguracionDto dto,
        CancellationToken cancellationToken
    )
    {
        _mapper.UpdateEntity(dto, config);
        config.FirmaJefeCarreraBase64 = _sensitiveData.Protect(dto.FirmaJefeCarreraBase64);
        await _repository.Update(config, cancellationToken);

        var result = _mapper.ToDto(config);
        result.FirmaJefeCarreraBase64 = dto.FirmaJefeCarreraBase64;
        return result;
    }

    private static Result<ConfiguracionDto> Invalid(string identifier, string message) =>
        Result<ConfiguracionDto>.Invalid(new ValidationError { Identifier = identifier, ErrorMessage = message });
}
