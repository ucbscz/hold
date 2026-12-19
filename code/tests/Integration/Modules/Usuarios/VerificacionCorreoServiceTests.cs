using Ardalis.Result;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Email;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Usuarios;

[TestFixture]
internal class VerificacionCorreoServiceTests : ServiceTest<VerificacionCorreoService>
{
    private readonly List<EmailMessage> _sent = [];

    protected override VerificacionCorreoService CreateService(ApplicationDbContext db)
    {
        _sent.Clear();
        return UsuariosTestHost.Build(db, new RecordingEmailSender(_sent))
            .GetRequiredService<VerificacionCorreoService>();
    }

    [TestCase("")]
    [TestCase("nadie@ucb.edu.bo")]
    public async Task Resend_UnknownEmail_SucceedsWithoutSending(string email)
    {
        var result = await Sut.Resend(email, default);

        result.IsSuccess.Should().BeTrue();
        _sent.Should().BeEmpty();
    }

    [Test]
    public async Task Resend_TooLongEmail_SucceedsWithoutSending()
    {
        (await Sut.Resend(new string('a', 256), default)).IsSuccess.Should().BeTrue();
        _sent.Should().BeEmpty();
    }

    [Test]
    public async Task Resend_VerifiedAccount_SucceedsWithoutSending()
    {
        await SeedUser(verified: true);

        (await Sut.Resend("u001@ucb.edu.bo", default)).IsSuccess.Should().BeTrue();
        _sent.Should().BeEmpty();
    }

    [Test]
    public async Task Resend_PendingAccount_SendsANewLinkThatConfirmsTheEmail()
    {
        await SeedUser(verified: false);

        var result = await Sut.Resend(" U001@ucb.edu.bo ", default);
        var token = Uri.UnescapeDataString(_sent.Single().Body.Split("token=")[1]);
        var confirm = await Sut.Confirm(token, default);

        result.IsSuccess.Should().BeTrue();
        _sent.Single().Recipient.Should().Be("u001@ucb.edu.bo");
        _sent.Single().Body.Should().Contain($"{UsuariosTestHost.FrontendUrl}/verificar?token=");
        confirm.IsSuccess.Should().BeTrue();
        Db.ChangeTracker.Clear();
        Db.Usuarios.Single().EmailVerificado.Should().BeTrue();
    }

    [TestCase("")]
    [TestCase(null)]
    public async Task Confirm_BlankToken_IsInvalid(string? token)
    {
        var result = await Sut.Confirm(token!, default);

        result.ValidationErrors.Should().ContainSingle(error => error.ErrorMessage == "Enlace de verificación inválido");
    }

    [Test]
    public async Task Confirm_TooLongToken_IsInvalid() =>
        (await Sut.Confirm(new string('x', 257), default)).Status.Should().Be(ResultStatus.Invalid);

    private async Task SeedUser(bool verified)
    {
        Db.Usuarios.Add(new Usuario { IdCarrera = 1, Carnet = "U001", Email = "u001@ucb.edu.bo", EmailVerificado = verified });
        await Db.SaveChangesAsync();
    }

    private sealed class RecordingEmailSender(List<EmailMessage> sent) : IEmailSender
    {
        public bool IsEnabled => true;

        public Task<bool> Send(EmailMessage message, CancellationToken cancellationToken)
        {
            sent.Add(message);
            return Task.FromResult(true);
        }
    }
}
