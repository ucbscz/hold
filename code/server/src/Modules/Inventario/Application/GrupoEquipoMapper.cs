using Riok.Mapperly.Abstractions;
using GrupoEquipoEntity = UCB_Hold.Server.Modules.Inventario.Domain.GrupoEquipo;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Application;

[Mapper]
public partial class GrupoEquipoMapper : IMapper<GrupoEquipoEntity, GrupoEquipoDto>
{
    [MapProperty("Categoria.Nombre", nameof(GrupoEquipoDto.NombreCategoria))]
    [MapProperty("Carrera.Codigo", nameof(GrupoEquipoDto.CodigoCarrera))]
    public partial GrupoEquipoDto ToDto(GrupoEquipoEntity entity);

    [MapperIgnoreTarget("Categoria")]
    [MapperIgnoreSource(nameof(GrupoEquipoDto.NombreCategoria))]
    [MapperIgnoreTarget("Carrera")]
    [MapperIgnoreSource(nameof(GrupoEquipoDto.CodigoCarrera))]
    [MapperIgnoreTarget(nameof(GrupoEquipoEntity.Cantidad))]
    [MapperIgnoreTarget(nameof(GrupoEquipoEntity.CostoPromedio))]
    public partial GrupoEquipoEntity ToEntity(GrupoEquipoDto dto);

    public partial IQueryable<GrupoEquipoDto> ProjectTo(IQueryable<GrupoEquipoEntity> source);
}
