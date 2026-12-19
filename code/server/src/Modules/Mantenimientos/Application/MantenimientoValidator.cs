using FluentValidation;

namespace UCB_Hold.Server.Modules.Mantenimientos.Application;

public class MantenimientoValidator : AbstractValidator<MantenimientoDto>
{
    public MantenimientoValidator(IEmpresaMantenimientoRepository empresas)
    {
        RuleFor(m => m.IdEmpresa)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .GreaterThan(0)
            .WithMessage("IdEmpresa requerido")
            .MustAsync((id, token) => empresas.Existe(id!.Value, token))
            .WithMessage("Empresa mantenimiento no existe");

        RuleFor(m => m.FechaMantenimiento).NotNull().WithMessage("Fecha mantenimiento requerida");

        RuleFor(m => m.FechaFinalMantenimiento).NotNull().WithMessage("Fecha final requerida");

        RuleFor(m => m.Costo)
            .GreaterThanOrEqualTo(0)
            .When(m => m.Costo.HasValue)
            .WithMessage("Costo no puede ser negativo");

        RuleFor(m => m)
            .Must(FechasOrdenadas)
            .WithMessage("Fecha inicio no puede ser posterior a fecha final");
    }

    private static bool FechasOrdenadas(MantenimientoDto mantenimiento) =>
        !(mantenimiento.FechaMantenimiento > mantenimiento.FechaFinalMantenimiento);
}
