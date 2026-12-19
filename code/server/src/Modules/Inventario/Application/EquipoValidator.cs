using FluentValidation;
using UCB_Hold.Server.Modules.Inventario.Domain;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public class EquipoValidator : AbstractValidator<EquipoDto>
{
    public EquipoValidator(IReferenciasInventario referencias)
    {
        AddUbicacionRules(referencias);
        RuleFor(e => e.CostoReferencia).GreaterThanOrEqualTo(0).When(e => e.CostoReferencia.HasValue);
        RuleFor(e => e.CodigoUcb).MaximumLength(256);
        AddGrupoRule(referencias);
        RuleFor(e => e.EstadoEquipo)
            .Must(EstadoValido)
            .WithMessage("Estado equipo inválido");
    }

    private void AddUbicacionRules(IReferenciasInventario referencias)
    {
        RuleFor(e => e.IdAmbiente)
            .MustAsync((id, token) => referencias.AmbienteExiste(id!.Value, token))
            .When(e => e.IdAmbiente.HasValue)
            .WithMessage("El ambiente no existe");
        RuleFor(e => e.IdProcedencia)
            .MustAsync((id, token) => referencias.ProcedenciaExiste(id!.Value, token))
            .When(e => e.IdProcedencia.HasValue)
            .WithMessage("La procedencia no existe");
        RuleFor(e => e.IdGavetero)
            .MustAsync((id, token) => referencias.GaveteroExiste(id!.Value, token))
            .When(e => e.IdGavetero > 0)
            .WithMessage("Gavetero no existe");
    }

    private void AddGrupoRule(IReferenciasInventario referencias) =>
        RuleFor(e => e.IdGrupoEquipo)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .GreaterThan(0)
            .WithMessage("IdGrupoEquipo requerido")
            .MustAsync((id, token) => referencias.GrupoEquipoExiste(id!.Value, token))
            .WithMessage("Grupo equipo no existe");

    private static bool EstadoValido(string? estado) =>
        string.IsNullOrEmpty(estado) || EstadoEquipoNombre.Validos.Contains(estado.ToLowerInvariant());
}
