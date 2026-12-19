using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Mantenimientos.Application;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Mantenimientos;

[TestFixture]
internal class EmpresaMantenimientoServiceTests : ServiceTest<ICrudService<EmpresaMantenimientoDto>>
{
    protected override ICrudService<EmpresaMantenimientoDto> CreateService(ApplicationDbContext db) =>
        InventarioTestHost.Build(db).GetRequiredService<ICrudService<EmpresaMantenimientoDto>>();

    [Test]
    public async Task Create_DuplicateNit_ReturnsValidationError()
    {
        await Sut.Create(new EmpresaMantenimientoDto { NombreEmpresa = "A", Nit = "123" });

        var result = await Sut.Create(new EmpresaMantenimientoDto { NombreEmpresa = "B", Nit = "123" });

        result.ValidationErrors.Select(error => error.ErrorMessage).Should().Contain("NIT ya registrado");
    }
}
