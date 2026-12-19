using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public sealed class ReferenciasInventario(ApplicationDbContext db) : IReferenciasInventario
{
    public Task<bool> AmbienteExiste(int id, CancellationToken token) =>
        db.Ambientes.AnyAsync(a => a.Id == id, token);

    public Task<bool> ProcedenciaExiste(int id, CancellationToken token) =>
        db.Procedencias.AnyAsync(p => p.Id == id, token);

    public Task<bool> CategoriaExiste(int id, CancellationToken token) =>
        db.Categorias.AnyAsync(c => c.Id == id && !c.EstadoEliminado, token);

    public async Task<bool> CategoriaNombreEnUso(string nombre, int? excludeId, CancellationToken token)
    {
        var existing = await db.Categorias.AsNoTracking()
            .Where(c => c.Nombre == nombre && !c.EstadoEliminado)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(token);
        return existing.HasValue && existing != excludeId;
    }

    public Task<bool> GrupoEquipoExiste(int id, CancellationToken token) =>
        db.GruposEquipos.AnyAsync(g => g.Id == id && !g.EstadoEliminado, token);

    public Task<bool> GrupoEquipoDuplicado(GrupoEquipoDto grupo, CancellationToken token) =>
        db.GruposEquipos.AnyAsync(
            g => g.Nombre == grupo.Nombre
                && g.Modelo == grupo.Modelo
                && g.Marca == grupo.Marca
                && !g.EstadoEliminado
                && g.Id != grupo.Id,
            token
        );

    public Task<bool> GaveteroExiste(int id, CancellationToken token) =>
        db.Gaveteros.AnyAsync(g => g.Id == id && !g.EstadoEliminado, token);

    public Task<bool> MuebleExiste(string nombre, CancellationToken token) =>
        db.Muebles.AnyAsync(m => m.Nombre == nombre && !m.EstadoEliminado, token);
}
