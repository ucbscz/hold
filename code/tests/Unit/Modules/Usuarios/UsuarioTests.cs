using FluentAssertions;
using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Tests.Unit.Modules.Usuarios;

[TestFixture]
internal class UsuarioTests
{
    private static readonly DateTime Expira = new(2026, 3, 10, 15, 0, 0, DateTimeKind.Utc);

    [Test]
    public void Registrar_GuardaLaCuentaSinVerificacionPendiente()
    {
        var usuario = new Usuario { TokenVerificacionHash = "viejo", TokenVerificacionExpira = Expira };

        usuario.Registrar("hash", emailVerificado: false, identidadExternaId: "oid-1");

        usuario.Contrasena.Should().Be("hash");
        usuario.EmailVerificado.Should().BeFalse();
        usuario.IdentidadExternaId.Should().Be("oid-1");
        usuario.TokenVerificacionHash.Should().BeNull();
        usuario.TokenVerificacionExpira.Should().BeNull();
    }

    [Test]
    public void CambiarContrasena_ReemplazaElHash()
    {
        var usuario = new Usuario { Contrasena = "viejo" };

        usuario.CambiarContrasena("nuevo");

        usuario.Contrasena.Should().Be("nuevo");
    }

    [Test]
    public void EmitirVerificacion_GuardaElTokenYSuVencimiento()
    {
        var usuario = new Usuario();

        usuario.EmitirVerificacion("token", Expira);

        usuario.TokenVerificacionHash.Should().Be("token");
        usuario.TokenVerificacionExpira.Should().Be(Expira);
    }

    [Test]
    public void RenovarSesion_GuardaElRefreshToken()
    {
        var usuario = new Usuario();

        usuario.RenovarSesion("refresh", Expira);

        usuario.RefreshToken.Should().Be("refresh");
        usuario.RefreshTokenExpiry.Should().Be(Expira);
    }

    [Test]
    public void CerrarSesion_QuitaElRefreshToken()
    {
        var usuario = new Usuario { RefreshToken = "refresh", RefreshTokenExpiry = Expira };

        usuario.CerrarSesion();

        usuario.RefreshToken.Should().BeNull();
        usuario.RefreshTokenExpiry.Should().BeNull();
    }

    [Test]
    public void CambiarBloqueo_AlDesbloquear_DescartaElMotivo()
    {
        var usuario = new Usuario();

        usuario.CambiarBloqueo(false, "atraso");

        usuario.Bloqueado.Should().BeFalse();
        usuario.MotivoBloqueo.Should().BeNull();
    }

    [Test]
    public void RestablecerContrasena_VerificaElCorreoYCierraLaSesion()
    {
        var usuario = new Usuario { EmailVerificado = false, RefreshToken = "refresh", RefreshTokenExpiry = Expira };

        usuario.RestablecerContrasena("hash");

        usuario.Contrasena.Should().Be("hash");
        usuario.EmailVerificado.Should().BeTrue();
        usuario.RefreshToken.Should().BeNull();
    }

    [Test]
    public void Reactivar_RestauraDesbloqueaYCierraLaSesion()
    {
        var usuario = new Usuario
        {
            EstadoEliminado = true,
            Bloqueado = true,
            MotivoBloqueo = "x",
            RefreshToken = "refresh",
        };

        usuario.Reactivar();

        usuario.EstadoEliminado.Should().BeFalse();
        usuario.Bloqueado.Should().BeFalse();
        usuario.RefreshToken.Should().BeNull();
    }
}
