using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Tests.Helpers;

internal static class TestCatalog
{
    public const int CategoriaId = 1;
    public const int GrupoId = 1;
    public const int EquipoId = 10;

    public static async Task SeedGrupo(ApplicationDbContext db)
    {
        db.Categorias.Add(new Categoria { Id = CategoriaId, Nombre = "General" });
        db.GruposEquipos.Add(new GrupoEquipo { Id = GrupoId, Nombre = "General", IdCategoria = CategoriaId });
        await db.SaveChangesAsync();
    }

    public static async Task SeedEquipo(ApplicationDbContext db)
    {
        await SeedGrupo(db);
        db.Equipos.Add(new Equipo { Id = EquipoId, CodigoImt = 123, Descripcion = "Eq1", NumeroSerial = "1", IdGrupoEquipo = GrupoId });
        await db.SaveChangesAsync();
    }
}
