using FluentValidation;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class MuebleValidator : AbstractValidator<MuebleDto>
{
    public MuebleValidator(IReferenciasInventario referencias)
    {
        RuleFor(m => m.IdAmbiente)
            .MustAsync(async (id, token) => !id.HasValue || await referencias.AmbienteExiste(id.Value, token))
            .WithMessage("Selecciona un ambiente existente");
        RuleFor(m => m.Nombre).NotEmpty().WithMessage("Nombre requerido");

        RuleFor(m => m.Costo)
            .GreaterThanOrEqualTo(0)
            .When(m => m.Costo.HasValue)
            .WithMessage("Costo no puede ser negativo");
    }
}
