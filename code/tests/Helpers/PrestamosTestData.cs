using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Tests.Helpers;

internal static class PrestamosTestData
{
    public const string Carnet = "U001";
    public const string OtroCarnet = "U002";
    public const string AdminCarnet = "ADMIN";
    public const int GrupoId = 1;
    public static readonly DateTime LunesNueveAm = new(2030, 1, 7, 13, 0, 0, DateTimeKind.Utc);

    public static async Task SeedCatalog(ApplicationDbContext db)
    {
        db.Usuarios.AddRange(
            new Usuario { IdCarrera = 1, Carnet = Carnet, Nombre = "Test", ApellidoPaterno = "User", Email = "u001@ucb.edu.bo" },
            new Usuario { IdCarrera = 1, Carnet = OtroCarnet, Nombre = "Otro", ApellidoPaterno = "User", Email = "u002@ucb.edu.bo" },
            new Usuario { IdCarrera = 1, Carnet = AdminCarnet, Nombre = "Ana", Email = "admin@ucb.edu.bo", Rol = TipoUsuario.Administrador }
        );
        db.Categorias.Add(new Categoria { Id = 1, Nombre = "General" });
        db.GruposEquipos.Add(new GrupoEquipo { Id = GrupoId, Nombre = "Grupo Test", Modelo = "M1", Marca = "Marca", IdCategoria = 1 });
        db.Equipos.AddRange(Equipo(1), Equipo(2));
        await db.SaveChangesAsync();
    }

    public static async Task<Prestamo> SeedLoan(
        ApplicationDbContext db,
        EstadoPrestamo estado,
        DateTime inicio,
        DateTime fin,
        params int[] equipoIds
    )
    {
        var loan = new Prestamo
        {
            Carnet = Carnet,
            EstadoPrestamo = estado,
            FechaSolicitud = inicio.AddDays(-1),
            FechaPrestamoEsperada = inicio,
            FechaDevolucionEsperada = fin,
        };
        db.Prestamos.Add(loan);
        await db.SaveChangesAsync();
        db.DetallesPrestamos.AddRange(equipoIds.Select(id => new DetallePrestamo
        {
            IdPrestamo = loan.Id,
            IdGrupoEquipo = GrupoId,
            IdEquipo = id,
        }));
        await db.SaveChangesAsync();
        return loan;
    }

    public static TController Controller<TController>(IServiceProvider services, string carnet, string? role = null)
        where TController : ControllerBase
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, carnet) };
        if (role != null)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var controller = ActivatorUtilities.CreateInstance<TController>(services);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) },
        };
        return controller;
    }

    public static string AdminRole => Permisos.Administrador;

    private static Equipo Equipo(int id) => new()
    {
        Id = id,
        IdGrupoEquipo = GrupoId,
        CodigoImt = id,
        CodigoUcb = $"UCB-00{id}",
        NumeroSerial = $"SER-00{id}",
        EstadoEquipo = EstadoEquipo.Operativo,
        FechaIngresoEquipo = new DateOnly(2024, 1, 1),
    };
}
