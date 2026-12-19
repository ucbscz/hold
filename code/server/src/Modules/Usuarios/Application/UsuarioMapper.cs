using Riok.Mapperly.Abstractions;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

[Mapper(EnumMappingStrategy = EnumMappingStrategy.ByName, EnumMappingIgnoreCase = true)]
public partial class UsuarioMapper : IMapper<UsuarioEntity, UsuarioDto>
{
    [MapperIgnoreTarget(nameof(UsuarioDto.Contrasena))]
    [MapperIgnoreTarget(nameof(UsuarioDto.CarreraNombre))]
    [MapperIgnoreTarget(nameof(UsuarioDto.AceptaTerminos))]
    [MapperIgnoreTarget(nameof(UsuarioDto.CodigoExterno))]
    [MapperIgnoreTarget(nameof(UsuarioDto.EmailVerificacionEnviada))]
    [MapperIgnoreTarget(nameof(UsuarioDto.ImagenPerfil))]
    [MapperIgnoreTarget(nameof(UsuarioDto.ImagenFrenteCarnet))]
    [MapperIgnoreTarget(nameof(UsuarioDto.ImagenAtrasCarnet))]
    [MapperIgnoreTarget(nameof(UsuarioDto.ImagenFirma))]
    public partial UsuarioDto ToDto(UsuarioEntity entity);

    [MapperIgnoreSource(nameof(UsuarioDto.AceptaTerminos))]
    [MapperIgnoreSource(nameof(UsuarioDto.CodigoExterno))]
    [MapperIgnoreSource(nameof(UsuarioDto.EmailVerificacionEnviada))]
    [MapperIgnoreTarget(nameof(UsuarioEntity.Contrasena))]
    [MapperIgnoreTarget(nameof(UsuarioEntity.Bloqueado))]
    [MapperIgnoreTarget(nameof(UsuarioEntity.MotivoBloqueo))]
    [MapperIgnoreTarget(nameof(UsuarioEntity.RefreshToken))]
    [MapperIgnoreTarget(nameof(UsuarioEntity.RefreshTokenExpiry))]
    [MapperIgnoreTarget(nameof(UsuarioEntity.EmailVerificado))]
    [MapperIgnoreTarget(nameof(UsuarioEntity.IdentidadExternaId))]
    [MapperIgnoreTarget(nameof(UsuarioEntity.TokenVerificacionHash))]
    [MapperIgnoreTarget(nameof(UsuarioEntity.TokenVerificacionExpira))]
    public partial UsuarioEntity ToEntity(UsuarioDto dto);

    [MapperIgnoreSource(nameof(UsuarioDto.AceptaTerminos))]
    [MapperIgnoreSource(nameof(UsuarioDto.CodigoExterno))]
    [MapperIgnoreSource(nameof(UsuarioDto.EmailVerificacionEnviada))]
    [MapperIgnoreSource(nameof(UsuarioDto.Contrasena))]
    public partial void Update(UsuarioDto source, UsuarioEntity destination);

    public partial IQueryable<UsuarioDto> ProjectTo(IQueryable<UsuarioEntity> source);

    private static string TipoUsuarioToString(TipoUsuario rol) => rol.ToString().ToLowerInvariant();
}
