using FluentAssertions;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Tests.Unit.Modules.Prestamos;

[TestFixture]
internal class PrestamoTests
{
    private static readonly DateTime Ahora = new(2026, 3, 10, 15, 0, 0, DateTimeKind.Utc);

    private static Prestamo EnEstado(EstadoPrestamo estado) =>
        new() { EstadoPrestamo = estado, FechaPrestamoEsperada = Ahora.AddDays(1) };

    [Test]
    public void IniciarSolicitud_DejaUnaSolicitudPendienteSinGestionPrevia()
    {
        var prestamo = new Prestamo
        {
            EstadoPrestamo = EstadoPrestamo.Finalizado,
            AutorizadoPor = "Ana",
            EntregadoPor = "Luis",
            MotivoRechazo = "x",
            FechaDevolucion = Ahora,
        };

        prestamo.IniciarSolicitud(Ahora, null, Ahora.AddDays(1), Ahora.AddDays(2));

        prestamo.EstadoPrestamo.Should().Be(EstadoPrestamo.Pendiente);
        prestamo.FechaSolicitud.Should().Be(Ahora);
        prestamo.FechaPrestamo.Should().Be(Ahora.AddDays(1));
        prestamo.FechaPrestamoEsperada.Should().Be(Ahora.AddDays(1));
        prestamo.FechaDevolucionEsperada.Should().Be(Ahora.AddDays(2));
        prestamo.AutorizadoPor.Should().BeNull();
        prestamo.EntregadoPor.Should().BeNull();
        prestamo.MotivoRechazo.Should().BeNull();
        prestamo.FechaDevolucion.Should().BeNull();
    }

    [Test]
    public void RechazoDeTransicion_TransicionNoPermitida_LaNombra()
    {
        var rechazo = EnEstado(EstadoPrestamo.Pendiente).RechazoDeTransicion(EstadoPrestamo.Activo, null, Ahora);

        rechazo.Should().Be("Transición 'pendiente' → 'activo' no permitida");
    }

    [Test]
    public void RechazoDeTransicion_RechazoSinMotivo_PideElMotivo()
    {
        var rechazo = EnEstado(EstadoPrestamo.Pendiente).RechazoDeTransicion(EstadoPrestamo.Rechazado, " ", Ahora);

        rechazo.Should().Be("Indica el motivo del rechazo");
    }

    [Test]
    public void RechazoDeTransicion_ObservacionDemasiadoLarga_LaRechaza()
    {
        var rechazo = EnEstado(EstadoPrestamo.Activo)
            .RechazoDeTransicion(EstadoPrestamo.Finalizado, new string('a', 1025), Ahora);

        rechazo.Should().Be("La observación no puede superar 1024 caracteres");
    }

    [Test]
    public void RechazoDeTransicion_AprobarConHorarioVencido_LoRechaza()
    {
        var prestamo = new Prestamo { EstadoPrestamo = EstadoPrestamo.Pendiente, FechaPrestamoEsperada = Ahora };

        prestamo
            .RechazoDeTransicion(EstadoPrestamo.Aprobado, null, Ahora)
            .Should()
            .Be("No se puede aprobar una reserva cuyo horario de inicio ya venció");
    }

    [Test]
    public void RechazoDeTransicion_TransicionValida_NoRechaza()
    {
        EnEstado(EstadoPrestamo.Pendiente).RechazoDeTransicion(EstadoPrestamo.Aprobado, null, Ahora).Should().BeNull();
    }

    [Test]
    public void Transicionar_Aprobar_RegistraQuienAutoriza()
    {
        var prestamo = EnEstado(EstadoPrestamo.Pendiente);

        prestamo.Transicionar(EstadoPrestamo.Aprobado, "Ana", null, Ahora);

        prestamo.EstadoPrestamo.Should().Be(EstadoPrestamo.Aprobado);
        prestamo.AutorizadoPor.Should().Be("Ana");
    }

    [Test]
    public void Transicionar_Entregar_RegistraQuienEntrega()
    {
        var prestamo = EnEstado(EstadoPrestamo.Aprobado);

        prestamo.Transicionar(EstadoPrestamo.Activo, "Luis", "ok", Ahora);

        prestamo.EstadoPrestamo.Should().Be(EstadoPrestamo.Activo);
        prestamo.EntregadoPor.Should().Be("Luis");
        prestamo.Observacion.Should().Be("ok");
    }

    [Test]
    public void Transicionar_Rechazar_GuardaElMotivoRecortado()
    {
        var prestamo = EnEstado(EstadoPrestamo.Pendiente);

        prestamo.Transicionar(EstadoPrestamo.Rechazado, "Ana", "  sin stock  ", Ahora);

        prestamo.MotivoRechazo.Should().Be("sin stock");
        prestamo.Observacion.Should().Be("  sin stock  ");
    }

    [Test]
    public void Transicionar_Finalizar_RegistraLaDevolucion()
    {
        var prestamo = EnEstado(EstadoPrestamo.Activo);

        prestamo.Transicionar(EstadoPrestamo.Finalizado, "Ana", null, Ahora);

        prestamo.FechaDevolucion.Should().Be(Ahora);
    }

    [Test]
    public void Transicionar_AlMismoEstado_EsIdempotente()
    {
        var prestamo = EnEstado(EstadoPrestamo.Aprobado);

        prestamo.Transicionar(EstadoPrestamo.Aprobado, "Ana", null, Ahora);

        prestamo.EstadoPrestamo.Should().Be(EstadoPrestamo.Aprobado);
        prestamo.AutorizadoPor.Should().Be("Ana");
    }

    [Test]
    public void Transicionar_TransicionNoPermitida_NoCambiaElEstado()
    {
        var prestamo = EnEstado(EstadoPrestamo.Finalizado);

        var transicionar = () => prestamo.Transicionar(EstadoPrestamo.Activo, "Ana", null, Ahora);

        transicionar.Should().Throw<InvalidOperationException>();
        prestamo.EstadoPrestamo.Should().Be(EstadoPrestamo.Finalizado);
    }

    [Test]
    public void Anotar_GuardaLaObservacionRecortada()
    {
        var prestamo = EnEstado(EstadoPrestamo.Activo);

        prestamo.Anotar("  revisar cable  ").Should().BeNull();

        prestamo.Observacion.Should().Be("revisar cable");
    }

    [Test]
    public void Anotar_ObservacionDemasiadoLarga_NoLaGuarda()
    {
        var prestamo = new Prestamo { Observacion = "previa" };

        prestamo.Anotar(new string('a', 1025)).Should().NotBeNull();

        prestamo.Observacion.Should().Be("previa");
    }

    [Test]
    public void DarDeBaja_CancelaYEliminaElPrestamo()
    {
        var prestamo = EnEstado(EstadoPrestamo.Finalizado);

        prestamo.DarDeBaja();

        prestamo.EstadoPrestamo.Should().Be(EstadoPrestamo.Cancelado);
        prestamo.EstadoEliminado.Should().BeTrue();
    }

    [Test]
    public void DetalleRegistrarRetorno_GuardaElEstadoDevuelto()
    {
        var detalle = new DetallePrestamo();

        detalle.RegistrarRetorno(EstadoEquipo.Inoperativo);

        detalle.EstadoEquipoRetorno.Should().Be(EstadoEquipo.Inoperativo);
    }
}
