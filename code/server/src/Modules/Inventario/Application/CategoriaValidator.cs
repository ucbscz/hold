using FluentValidation;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class CategoriaValidator : AbstractValidator<CategoriaDto>
{
    public CategoriaValidator(IReferenciasInventario referencias)
    {
        RuleFor(categoria => categoria.Nombre).NotEmpty().WithMessage("Nombre requerido");

        RuleFor(categoria => categoria)
            .MustAsync(async (dto, token) => !await referencias.CategoriaNombreEnUso(dto.Nombre!, dto.Id, token))
            .When(categoria => !string.IsNullOrEmpty(categoria.Nombre))
            .WithMessage("Ya existe una categoría con ese nombre");
    }
}
