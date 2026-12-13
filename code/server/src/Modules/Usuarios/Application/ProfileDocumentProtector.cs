using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class ProfileDocumentProtector
{
    private readonly SensitiveDataProtector _sensitiveData;

    public ProfileDocumentProtector(SensitiveDataProtector sensitiveData) => _sensitiveData = sensitiveData;

    public void Protect(UsuarioDto dto, UsuarioEntity? existing)
    {
        dto.ImagenPerfil = ProtectOrKeep(dto.ImagenPerfil, existing?.ImagenPerfil);
        dto.ImagenFrenteCarnet = ProtectOrKeep(dto.ImagenFrenteCarnet, existing?.ImagenFrenteCarnet);
        dto.ImagenAtrasCarnet = ProtectOrKeep(dto.ImagenAtrasCarnet, existing?.ImagenAtrasCarnet);
        dto.ImagenFirma = ProtectOrKeep(dto.ImagenFirma, existing?.ImagenFirma);
    }

    public void Reveal(UsuarioDto dto, UsuarioEntity user)
    {
        dto.ImagenPerfil = _sensitiveData.Unprotect(user.ImagenPerfil);
        dto.ImagenFrenteCarnet = _sensitiveData.Unprotect(user.ImagenFrenteCarnet);
        dto.ImagenAtrasCarnet = _sensitiveData.Unprotect(user.ImagenAtrasCarnet);
        dto.ImagenFirma = _sensitiveData.Unprotect(user.ImagenFirma);
    }

    private byte[]? ProtectOrKeep(byte[]? value, byte[]? current) =>
        value == null ? current : _sensitiveData.Protect(value);
}
