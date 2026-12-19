using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class CodigoExternoService(ICodigoAutenticacionRepository repository)
{
    private const int MaxTokenLength = 256;
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    public async Task<string> Create(
        string type,
        IdentidadExterna identidad,
        CancellationToken cancellationToken
    )
    {
        var token = AuthTokenGenerator.Create();
        await repository.Create(
            new CodigoAutenticacion
            {
                Hash = AuthTokenGenerator.Hash(token),
                Tipo = type,
                Email = identidad.Email,
                IdentidadExternaId = identidad.Id,
                Nombre = identidad.Nombre,
                ApellidoPaterno = identidad.ApellidoPaterno,
                ApellidoMaterno = identidad.ApellidoMaterno,
                Expira = DateTime.UtcNow.Add(Lifetime),
            },
            cancellationToken
        );
        return token;
    }

    public Task<CodigoAutenticacion?> Get(string token, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength
            ? Task.FromResult<CodigoAutenticacion?>(null)
            : repository.GetActive(AuthTokenGenerator.Hash(token), cancellationToken);

    public async Task<CodigoAutenticacion?> GetRegistro(string? token, CancellationToken cancellationToken)
    {
        var registro = await Get(token ?? string.Empty, cancellationToken);
        return registro?.Tipo == TipoCodigoExterno.Registro ? registro : null;
    }

    public Task<bool> Consume(string token, CancellationToken cancellationToken) =>
        repository.Consume(AuthTokenGenerator.Hash(token), cancellationToken);
}
