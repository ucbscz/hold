using FluentValidation;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class GaveteroValidator : AbstractValidator<GaveteroDto>
{
    public GaveteroValidator(IReferenciasInventario referencias)
    {
        RuleFor(g => g.Nombre).NotEmpty().WithMessage("Nombre requerido");

        RuleFor(g => g.NombreMueble)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("NombreMueble requerido")
            .MustAsync((nombre, token) => referencias.MuebleExiste(nombre!, token))
            .WithMessage("Mueble no existe");
    }
}
