using FluentAssertions;
using UCB_Hold.Server.Modules.Inventario.Domain;

namespace UCB_Hold.Tests.Unit.Modules.Inventario;

[TestFixture]
internal class GrupoEquipoTests
{
    [Test]
    public void ActualizarExistencias_PromediaElCostoDeLosEquipos()
    {
        var grupo = new GrupoEquipo();

        grupo.ActualizarExistencias(4, 1000);

        grupo.Cantidad.Should().Be(4);
        grupo.CostoPromedio.Should().Be(250m);
    }

    [Test]
    public void ActualizarExistencias_SinEquipos_DejaElCostoEnCero()
    {
        var grupo = new GrupoEquipo { Cantidad = 3, CostoPromedio = 10m };

        grupo.ActualizarExistencias(0, 0);

        grupo.Cantidad.Should().Be(0);
        grupo.CostoPromedio.Should().Be(0m);
    }
}
