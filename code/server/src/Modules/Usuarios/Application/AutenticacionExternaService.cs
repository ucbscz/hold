using System.Security.Claims;
using Ardalis.Result;
using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class AutenticacionExternaService(
    CodigoExternoService codes,
    IUsuarioSesionRepository users,
    IUsuarioCuentaRepository cuentas,
    SesionService sesiones,
    InstitutionalEmailPolicy institutionalEmail,
    ExternalAuthRedirects redirects
)
{
    public async Task<string> Completar(
        ClaimsPrincipal principal,
        string? origen,
        CancellationToken cancellationToken
    )
    {
        var result = await Begin(principal, cancellationToken);
        return result.IsSuccess
            ? redirects.Login(result.Value)
            : redirects.Error(origen, ExternalAuthRedirects.CuentaRechazada);
    }

    public async Task<Result<string>> Begin(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var identidad = IdentidadExterna.From(principal);
        if (string.IsNullOrWhiteSpace(identidad.Id) || !institutionalEmail.Accepts(identidad.Email))
            return Result<string>.Unauthorized($"Debes usar una cuenta institucional {institutionalEmail.Suffix}");

        var (user, _) = await users.GetByEmailWithCarrera(identidad.Email, cancellationToken);
        if (user == null)
            return Result<string>.Success(await codes.Create(TipoCodigoExterno.Registro, identidad, cancellationToken));

        if (user.VinculadoAOtraIdentidad(identidad.Id))
            return Result<string>.Unauthorized("El correo ya está vinculado con otra cuenta institucional");

        await Vincular(identidad, cancellationToken);
        return Result<string>.Success(await codes.Create(TipoCodigoExterno.Login, identidad, cancellationToken));
    }

    public async Task<Result<ExternalAuthDto>> Exchange(string token, CancellationToken cancellationToken)
    {
        var code = await codes.Get(token, cancellationToken);
        if (code == null)
            return Result<ExternalAuthDto>.Unauthorized("El acceso con la cuenta institucional expiró o ya fue utilizado");

        if (code.Tipo == TipoCodigoExterno.Registro)
            return Result<ExternalAuthDto>.Success(ExternalAuthDto.Registro(token, code));

        return await IniciarSesion(token, code, cancellationToken);
    }

    private async Task Vincular(IdentidadExterna identidad, CancellationToken cancellationToken)
    {
        var cuenta = await cuentas.GetTrackedByEmail(identidad.Email, cancellationToken);
        cuenta!.VincularIdentidadExterna(identidad.Id);
        await cuentas.Save(cuenta, cancellationToken);
    }

    private async Task<Result<ExternalAuthDto>> IniciarSesion(
        string token,
        CodigoAutenticacion code,
        CancellationToken cancellationToken
    )
    {
        if (!await codes.Consume(token, cancellationToken))
            return Result<ExternalAuthDto>.Unauthorized("El acceso con la cuenta institucional ya fue utilizado");

        var (user, careerName) = await users.GetByEmailWithCarrera(code.Email, cancellationToken);
        if (user == null || user.IdentidadExternaId != code.IdentidadExternaId)
            return Result<ExternalAuthDto>.Unauthorized("No se pudo vincular la cuenta institucional");

        return Result<ExternalAuthDto>.Success(new ExternalAuthDto
        {
            Sesion = await sesiones.Issue(user, careerName, cancellationToken),
        });
    }
}
