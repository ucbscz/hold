using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class UsuarioEdicion(
    UsuarioMapper mapper,
    UsuarioCarreras carreras,
    ProfileDocumentProtector documents
)
{
    public static void PreserveTraceableFields(UsuarioDto dto, UsuarioEntity existing)
    {
        dto.Carnet = existing.Carnet;
        dto.Nombre = existing.Nombre;
        dto.ApellidoPaterno = existing.ApellidoPaterno;
        dto.ApellidoMaterno = existing.ApellidoMaterno;
        dto.Email = existing.Email;
        dto.IdCarrera = existing.IdCarrera;
        dto.Rol = existing.Rol.ToString().ToLowerInvariant();
    }

    public async Task Apply(
        UsuarioDto dto,
        UsuarioEntity existing,
        bool isAdmin,
        CancellationToken cancellationToken
    )
    {
        if (isAdmin)
            await carreras.Resolve(dto, cancellationToken);
        documents.Protect(dto, existing);
        mapper.Update(dto, existing);

        if (isAdmin && (dto.IdCarrera ?? 0) > 0)
            existing.IdCarrera = dto.IdCarrera!.Value;

        if (!string.IsNullOrWhiteSpace(dto.Contrasena))
            existing.CambiarContrasena(PasswordHashing.Hash(dto.Contrasena));
    }
}
