using System.Text.RegularExpressions;
using Ardalis.Result;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Email;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;
using BCryptLib = BCrypt.Net.BCrypt;

namespace UCB_Hold.Tests.Integration.Modules.Usuarios;

[TestFixture]
internal class RecuperacionContrasenaServiceTests : ServiceTest<RecuperacionContrasenaService>
{
    private const string NewPassword = "Nueva@1234";
    private RecordingEmailSender _email = null!;

    protected override RecuperacionContrasenaService CreateService(ApplicationDbContext db)
    {
        _email = new RecordingEmailSender();
        return UsuariosTestHost.Build(db, _email).GetRequiredService<RecuperacionContrasenaService>();
    }

    [SetUp]
    public async Task SeedUser()
    {
        Db.Usuarios.Add(new Usuario
        {
            IdCarrera = 1,
            Carnet = "U001",
            Email = "u001@ucb.edu.bo",
            Contrasena = "old-hash",
            EmailVerificado = false,
            TokenVerificacionHash = "pending",
            RefreshToken = "refresh",
            RefreshTokenExpiry = DateTime.UtcNow.AddDays(1),
        });
        await Db.SaveChangesAsync();
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task Request_BlankEmail_IsInvalid(string email)
    {
        var result = await Sut.Request(email, default);

        result.Status.Should().Be(ResultStatus.Invalid);
        result.ValidationErrors.Should().ContainSingle(error => error.ErrorMessage == "Ingresa un correo institucional válido");
    }

    [Test]
    public async Task Request_TooLongEmail_IsInvalid() =>
        (await Sut.Request(new string('a', 256), default)).Status.Should().Be(ResultStatus.Invalid);

    [Test]
    public async Task Request_UnknownEmail_IsNotFound()
    {
        var result = await Sut.Request("nadie@ucb.edu.bo", default);

        result.Status.Should().Be(ResultStatus.NotFound);
        result.Errors.Should().ContainSingle("No encontramos una cuenta con ese correo");
    }

    [Test]
    public async Task Request_WithoutEmailDelivery_IsError()
    {
        var service = UsuariosTestHost.Build(Db).GetRequiredService<RecuperacionContrasenaService>();

        var result = await service.Request("u001@ucb.edu.bo", default);

        result.Status.Should().Be(ResultStatus.Error);
        result.Errors.Should().ContainSingle("El envío de correo no está configurado. Contacta con un administrador");
    }

    [Test]
    public async Task Request_DeliveryFailure_IsError()
    {
        _email.Accepts = false;

        var result = await Sut.Request("u001@ucb.edu.bo", default);

        result.Status.Should().Be(ResultStatus.Error);
        result.Errors.Should().ContainSingle("No se pudo enviar el correo de recuperación");
    }

    [Test]
    public async Task Reset_WithEmailedCode_ChangesPasswordAndClosesSessionsOnce()
    {
        (await Sut.Request(" U001@ucb.edu.bo ", default)).IsSuccess.Should().BeTrue();
        var code = Regex.Match(_email.Message!.Body, "[0-9]{6}").Value;

        var reset = await Sut.Reset("u001@ucb.edu.bo", code, NewPassword, default);
        var replay = await Sut.Reset("u001@ucb.edu.bo", code, NewPassword, default);

        reset.IsSuccess.Should().BeTrue();
        _email.Message.Recipient.Should().Be("u001@ucb.edu.bo");
        Db.ChangeTracker.Clear();
        var stored = Db.Usuarios.Single();
        BCryptLib.Verify(NewPassword, stored.Contrasena).Should().BeTrue();
        stored.EmailVerificado.Should().BeTrue();
        stored.TokenVerificacionHash.Should().BeNull();
        stored.RefreshToken.Should().BeNull();
        stored.RefreshTokenExpiry.Should().BeNull();
        replay.ValidationErrors.Should().ContainSingle(error => error.ErrorMessage == "El enlace ya fue utilizado o expiró");
    }

    [Test]
    public async Task Reset_UserRemovedAfterRequest_IsInvalid()
    {
        await Sut.Request("u001@ucb.edu.bo", default);
        var code = Regex.Match(_email.Message!.Body, "[0-9]{6}").Value;
        Db.Usuarios.Single().EstadoEliminado = true;
        await Db.SaveChangesAsync();

        var result = await Sut.Reset("u001@ucb.edu.bo", code, NewPassword, default);

        result.Status.Should().Be(ResultStatus.Invalid);
    }

    [TestCase("", "123456")]
    [TestCase("u001@ucb.edu.bo", "")]
    [TestCase("u001@ucb.edu.bo", "12345")]
    [TestCase("u001@ucb.edu.bo", "123456")]
    public async Task Reset_InvalidToken_IsInvalid(string email, string token)
    {
        var result = await Sut.Reset(email, token, NewPassword, default);

        result.ValidationErrors.Should().ContainSingle(error => error.ErrorMessage == "El enlace ya fue utilizado o expiró");
    }

    [Test]
    public async Task Reset_TooLongEmail_IsInvalid() =>
        (await Sut.Reset(new string('a', 256), "123456", NewPassword, default)).Status.Should().Be(ResultStatus.Invalid);

    [TestCase("", "La contraseña debe tener al menos 8 caracteres")]
    [TestCase("Ab1!", "La contraseña debe tener al menos 8 caracteres")]
    [TestCase("abcdefg1!", "La contraseña debe tener al menos una mayúscula")]
    [TestCase("Abcdefgh!", "La contraseña debe tener al menos un número")]
    [TestCase("Abcdefgh1", "La contraseña debe tener al menos un carácter especial")]
    public async Task Reset_WeakPassword_IsInvalid(string password, string message)
    {
        var result = await Sut.Reset("u001@ucb.edu.bo", "123456", password, default);

        result.ValidationErrors.Should().ContainSingle(error =>
            error.Identifier == "Contrasena" && error.ErrorMessage == message);
    }

    [Test]
    public async Task Reset_TooLongPassword_IsInvalid()
    {
        var result = await Sut.Reset("u001@ucb.edu.bo", "123456", "A1!" + new string('a', 70), default);

        result.ValidationErrors.Should().ContainSingle(error =>
            error.ErrorMessage == "La contraseña no puede superar 72 caracteres");
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public bool Accepts { get; set; } = true;
        public EmailMessage? Message { get; private set; }
        public bool IsEnabled => true;

        public Task<bool> Send(EmailMessage message, CancellationToken cancellationToken)
        {
            Message = message;
            return Task.FromResult(Accepts);
        }
    }
}
