using FluentValidation;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public class CarreraValidator : AbstractValidator<CarreraDto>
{
    public CarreraValidator(ICarreraConsultas carreras)
    {
        RuleFor(carrera => carrera.Nombre).NotEmpty().WithMessage("Nombre requerido");

        RuleFor(carrera => carrera)
            .MustAsync(
                async (dto, cancellationToken) =>
                {
                    var existingId = await carreras.FindIdByName(dto.Nombre!, cancellationToken);
                    return existingId == null || existingId == dto.Id;
                }
            )
            .When(carrera => !string.IsNullOrEmpty(carrera.Nombre))
            .WithMessage("Ya existe una carrera con ese nombre");

        RuleFor(carrera => carrera.Codigo)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Código requerido")
            .Matches("^[A-Z0-9]{2,10}$")
            .WithMessage("El código debe tener de 2 a 10 letras mayúsculas o números");

        RuleFor(carrera => carrera)
            .MustAsync(
                async (dto, cancellationToken) =>
                    !await carreras.CodigoEnUso(dto.Codigo!, dto.Id, cancellationToken)
            )
            .When(carrera => !string.IsNullOrEmpty(carrera.Codigo))
            .WithMessage("Ya existe una carrera con ese código");
    }
}
