namespace UCB_Hold.Server.Modules.Inventario.Application;

public interface IEquipoConsultas
{
    Task<Dictionary<int, int>> IdsPorCodigoImt(IReadOnlyCollection<int> codigosImt);

    Task<Dictionary<int, EquipoResumen>> Resumenes(IReadOnlyCollection<int> ids);
}

public sealed record EquipoResumen(int CodigoImt, string? NombreGrupo);
