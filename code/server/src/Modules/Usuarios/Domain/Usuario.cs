using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Usuarios.Domain;

public class Usuario : Entity
{
    public string Carnet { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string ApellidoPaterno { get; set; } = string.Empty;
    public string ApellidoMaterno { get; set; } = string.Empty;
    public TipoUsuario Rol { get; set; } = TipoUsuario.Estudiante;
    public string Contrasena { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string? TelefonoReferencia { get; set; }
    public string? NombreReferencia { get; set; }
    public string? EmailReferencia { get; set; }
    public int IdCarrera { get; set; }
    public bool Bloqueado { get; set; }
    public string? MotivoBloqueo { get; set; }
    public byte[]? ImagenPerfil { get; set; }
    public byte[]? ImagenFrenteCarnet { get; set; }
    public byte[]? ImagenAtrasCarnet { get; set; }
    public byte[]? ImagenFirma { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
    public bool EmailVerificado { get; set; } = true;
    public string? IdentidadExternaId { get; set; }
    public string? TokenVerificacionHash { get; set; }
    public DateTime? TokenVerificacionExpira { get; set; }

    public static string? MotivoDeBloqueo(bool bloqueado, string? motivo) => bloqueado ? motivo : null;

    public void CambiarBloqueo(bool bloqueado, string? motivo)
    {
        Bloqueado = bloqueado;
        MotivoBloqueo = MotivoDeBloqueo(bloqueado, motivo);
    }

    public bool VinculadoAOtraIdentidad(string identidadExternaId) =>
        !string.IsNullOrWhiteSpace(IdentidadExternaId) && IdentidadExternaId != identidadExternaId;

    public void VincularIdentidadExterna(string identidadExternaId)
    {
        IdentidadExternaId = identidadExternaId;
        MarcarCorreoVerificado();
    }

    public void MarcarCorreoVerificado()
    {
        EmailVerificado = true;
        TokenVerificacionHash = null;
        TokenVerificacionExpira = null;
    }

    public void RestablecerContrasena(string contrasenaHash)
    {
        Contrasena = contrasenaHash;
        MarcarCorreoVerificado();
        CerrarSesion();
    }

    public void Reactivar()
    {
        EstadoEliminado = false;
        CambiarBloqueo(false, null);
        CerrarSesion();
    }

    private void CerrarSesion()
    {
        RefreshToken = null;
        RefreshTokenExpiry = null;
    }
}
