using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

public class AvisoDisponibilidadRepository : IAvisoDisponibilidadRepository
{
    private readonly ApplicationDbContext _db;

    public AvisoDisponibilidadRepository(ApplicationDbContext db) => _db = db;

    public async Task Add(AvisoDisponibilidad aviso)
    {
        _db.AvisosDisponibilidad.Add(aviso);
        await _db.SaveChangesAsync();
    }

    public async Task<List<AvisoDisponibilidad>> GetPending()
    {
        await using var _ = await _db.RunAsSystemAsync();
        return await _db
            .AvisosDisponibilidad.AsNoTracking()
            .Where(a => !a.Notificado && !a.EstadoEliminado)
            .ToListAsync();
    }

    public async Task MarkAsNotified(IReadOnlyCollection<int> ids)
    {
        if (ids.Count == 0)
            return;

        await using var _ = await _db.RunAsSystemAsync();
        var pending = _db.AvisosDisponibilidad.Where(a => ids.Contains(a.Id) && !a.EstadoEliminado);

        if (_db.Database.IsRelational())
            await pending.ExecuteUpdateAsync(s => s.SetProperty(a => a.Notificado, true));
        else
            await MarkTracked(pending);
    }

    private async Task MarkTracked(IQueryable<AvisoDisponibilidad> pending)
    {
        foreach (var aviso in await pending.ToListAsync())
            aviso.Notificado = true;

        await _db.SaveChangesAsync();
    }
}
