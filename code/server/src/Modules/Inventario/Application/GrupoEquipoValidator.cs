using FluentValidation;
using UCB_Hold.Server.Modules.Usuarios.Application;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class GrupoEquipoValidator : AbstractValidator<GrupoEquipoDto>
{
    public GrupoEquipoValidator(IReferenciasInventario referencias, ICarreraConsultas carreras)
    {
        RuleFor(g => g.Nombre).NotEmpty().WithMessage("Nombre requerido");
        RuleFor(g => g.Modelo).NotEmpty().WithMessage("Modelo requerido");
        RuleFor(g => g.Marca).NotEmpty().WithMessage("Marca requerida");

        RuleFor(g => g.TiempoMaximoPrestamoDias)
            .NotNull()
            .InclusiveBetween(1, 365)
            .WithMessage("El tiempo máximo de préstamo debe estar entre 1 y 365 días");

        AddCategoriaRule(referencias);

        RuleFor(g => g.IdCarrera)
            .MustAsync((id, token) => carreras.Exists(id!.Value, token))
            .When(g => g.IdCarrera.HasValue)
            .WithMessage("La carrera no existe");

        AddUniqueGroupRule(referencias);
    }

    private void AddCategoriaRule(IReferenciasInventario referencias) =>
        RuleFor(g => g.IdCategoria)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .GreaterThan(0)
            .WithMessage("IdCategoria requerido")
            .MustAsync((id, token) => referencias.CategoriaExiste(id!.Value, token))
            .WithMessage("Categoría no existe");

    private void AddUniqueGroupRule(IReferenciasInventario referencias) =>
        RuleFor(g => g)
            .MustAsync(async (dto, token) => !await referencias.GrupoEquipoDuplicado(dto, token))
            .When(IdentificacionCompleta)
            .WithMessage("Ya existe un grupo con ese nombre, modelo y marca");

    private static bool IdentificacionCompleta(GrupoEquipoDto grupo) =>
        !string.IsNullOrEmpty(grupo.Nombre)
        && !string.IsNullOrEmpty(grupo.Modelo)
        && !string.IsNullOrEmpty(grupo.Marca);
}
