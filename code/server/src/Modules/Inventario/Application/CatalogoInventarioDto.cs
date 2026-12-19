using FluentValidation;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Modules.Usuarios.Application;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class CatalogoInventarioDto : IIdentifiedDto
{
    public int? Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? CarnetAdministrador { get; set; }
    public string? NombreAdministrador { get; set; }
}

public sealed class CatalogoInventarioValidator : AbstractValidator<CatalogoInventarioDto>
{
    public CatalogoInventarioValidator(IUsuarioConsultas usuarios)
    {
        RuleFor(c => c.Nombre).NotEmpty().MaximumLength(255);
        RuleFor(c => c.CarnetAdministrador)
            .MustAsync((carnet, token) => usuarios.EsAdministradorLaboratorioHabilitado(carnet!, token))
            .When(c => c.CarnetAdministrador != null)
            .WithMessage("Selecciona un administrador de laboratorio habilitado");
    }
}
