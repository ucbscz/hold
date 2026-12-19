using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Usuarios.Domain;

public class Usuario : Entity
{
    private string _contrasena = string.Empty;
    private bool _bloqueado;
    private string? _motivoBloqueo;
    private string? _refreshToken;
    private DateTime? _refreshTokenExpiry;
    private bool _emailVerificado = true;
    private string? _identidadExternaId;
    private string? _tokenVerificacionHash;
    private DateTime? _tokenVerificacionExpira;

    public string Carnet { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string ApellidoPaterno { get; set; } = string.Empty;
    public string ApellidoMaterno { get; set; } = string.Empty;
    public TipoUsuario Rol { get; set; } = TipoUsuario.Estudiante;
    public string Contrasena { get => _contrasena; init => _contrasena = value; }
    public string Email { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string? TelefonoReferencia { get; set; }
    public string? NombreReferencia { get; set; }
    public string? EmailReferencia { get; set; }
    public int IdCarrera { get; set; }
    public bool Bloqueado { get => _bloqueado; init => _bloqueado = value; }
    public string? MotivoBloqueo { get => _motivoBloqueo; init => _motivoBloqueo = value; }
    public byte[]? ImagenPerfil { get; set; }
    public byte[]? ImagenFrenteCarnet { get; set; }
    public byte[]? ImagenAtrasCarnet { get; set; }
    public byte[]? ImagenFirma { get; set; }
    public string? RefreshToken { get => _refreshToken; init => _refreshToken = value; }
    public DateTime? RefreshTokenExpiry { get => _refreshTokenExpiry; init => _refreshTokenExpiry = value; }
    public bool EmailVerificado { get => _emailVerificado; init => _emailVerificado = value; }
    public string? IdentidadExternaId { get => _identidadExternaId; init => _identidadExternaId = value; }
    public string? TokenVerificacionHash { get => _tokenVerificacionHash; init => _tokenVerificacionHash = value; }
    public DateTime? TokenVerificacionExpira { get => _tokenVerificacionExpira; init => _tokenVerificacionExpira = value; }

    public static string? MotivoDeBloqueo(bool bloqueado, string? motivo) => bloqueado ? motivo : null;

    public void CambiarBloqueo(bool bloqueado, string? motivo)
    {
        _bloqueado = bloqueado;
        _motivoBloqueo = MotivoDeBloqueo(bloqueado, motivo);
    }

    public void Registrar(string contrasenaHash, bool emailVerificado, string? identidadExternaId)
    {
        _contrasena = contrasenaHash;
        _emailVerificado = emailVerificado;
        _identidadExternaId = identidadExternaId;
        _tokenVerificacionHash = null;
        _tokenVerificacionExpira = null;
    }

    public void CambiarContrasena(string contrasenaHash) => _contrasena = contrasenaHash;

    public void EmitirVerificacion(string tokenHash, DateTime expira)
    {
        _tokenVerificacionHash = tokenHash;
        _tokenVerificacionExpira = expira;
    }

    public void RenovarSesion(string? tokenHash, DateTime? expira)
    {
        _refreshToken = tokenHash;
        _refreshTokenExpiry = expira;
    }

    public bool VinculadoAOtraIdentidad(string identidadExternaId) =>
        !string.IsNullOrWhiteSpace(IdentidadExternaId) && IdentidadExternaId != identidadExternaId;

    public void VincularIdentidadExterna(string identidadExternaId)
    {
        _identidadExternaId = identidadExternaId;
        MarcarCorreoVerificado();
    }

    public void MarcarCorreoVerificado()
    {
        _emailVerificado = true;
        _tokenVerificacionHash = null;
        _tokenVerificacionExpira = null;
    }

    public void RestablecerContrasena(string contrasenaHash)
    {
        _contrasena = contrasenaHash;
        MarcarCorreoVerificado();
        CerrarSesion();
    }

    public void Reactivar()
    {
        Restaurar();
        CambiarBloqueo(false, null);
        CerrarSesion();
    }

    public void CerrarSesion()
    {
        _refreshToken = null;
        _refreshTokenExpiry = null;
    }
}
