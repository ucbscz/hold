namespace UCB_Hold.Server.Modules.Inventario.Application;

public interface IReferenciasInventario
{
    Task<bool> AmbienteExiste(int id, CancellationToken token);

    Task<bool> ProcedenciaExiste(int id, CancellationToken token);

    Task<bool> CategoriaExiste(int id, CancellationToken token);

    Task<bool> CategoriaNombreEnUso(string nombre, int? excludeId, CancellationToken token);

    Task<bool> GrupoEquipoExiste(int id, CancellationToken token);

    Task<bool> GrupoEquipoDuplicado(GrupoEquipoDto grupo, CancellationToken token);

    Task<bool> GaveteroExiste(int id, CancellationToken token);

    Task<bool> MuebleExiste(string nombre, CancellationToken token);
}
