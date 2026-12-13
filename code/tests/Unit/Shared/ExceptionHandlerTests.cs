using System.Diagnostics;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Npgsql;
using UCB_Hold.Server.Shared.Observability;

namespace UCB_Hold.Tests.Unit.Shared;

[TestFixture]
public class ExceptionHandlerTests
{
    private const string InternalError = "Error interno del servidor. Por favor intenta de nuevo más tarde.";

    private Mock<ILogger<ExceptionHandler>> _loggerMock = null!;
    private ServiceProvider _services = null!;
    private DefaultHttpContext _httpContext = null!;

    [SetUp]
    public void SetUp()
    {
        _loggerMock = new Mock<ILogger<ExceptionHandler>>();
        _loggerMock.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _services = new ServiceCollection().AddLogging().AddObservability().BuildServiceProvider();
        _httpContext = new DefaultHttpContext { RequestServices = _services };
        _httpContext.Response.Body = new MemoryStream();
    }

    [TearDown]
    public void TearDown() => _services.Dispose();

    [Test]
    public async Task TryHandleAsync_KeyNotFoundException_Returns404ProblemDetails()
    {
        await Handle(new KeyNotFoundException("Item not found"));

        _httpContext.Response.StatusCode.Should().Be(404);
        _httpContext.Response.ContentType.Should().StartWith("application/problem+json");
        var problem = await GetProblem();
        problem.Status.Should().Be(404);
        problem.Detail.Should().Be("Recurso no encontrado");
        problem.Detail.Should().NotContain("Item not found");
    }

    [Test]
    public async Task TryHandleAsync_DbUpdateException_Returns409()
    {
        await Handle(new DbUpdateException("DB Error"));

        _httpContext.Response.StatusCode.Should().Be(409);
        (await GetProblem()).Detail.Should().Be("Conflicto al guardar: registro duplicado o restricción violada");
    }

    [Test]
    public async Task TryHandleAsync_DbSchemaException_Returns500()
    {
        var postgresException = new PostgresException(
            "relation does not exist",
            "ERROR",
            "ERROR",
            PostgresErrorCodes.UndefinedTable
        );

        await Handle(new DbUpdateException("DB Error", postgresException));

        _httpContext.Response.StatusCode.Should().Be(500);
        (await GetProblem()).Detail.Should().Be(InternalError);
    }

    [Test]
    public async Task TryHandleAsync_InvalidOperationException_Returns500WithoutInternalDetails()
    {
        await Handle(new InvalidOperationException("Invalid Op"));

        _httpContext.Response.StatusCode.Should().Be(500);
        var body = await ReadBody();
        body.Should().Contain(InternalError);
        body.Should().NotContain("Invalid Op");
        body.Should().NotContain("InvalidOperationException");
    }

    [Test]
    public async Task TryHandleAsync_ArgumentException_Returns400()
    {
        await Handle(new ArgumentException("Bad Arg"));

        _httpContext.Response.StatusCode.Should().Be(400);
        var problem = await GetProblem();
        problem.Detail.Should().Be("Solicitud inválida");
        problem.Detail.Should().NotContain("Bad Arg");
    }

    [Test]
    public async Task TryHandleAsync_UnhandledException_Returns500()
    {
        await Handle(new InvalidDataException("Unexpected error"));

        _httpContext.Response.StatusCode.Should().Be(500);
        (await GetProblem()).Detail.Should().Be(InternalError);
    }

    [Test]
    public async Task TryHandleAsync_WithActiveTrace_ReturnsTraceIdOfTheRequest()
    {
        using var activity = new Activity("request").SetIdFormat(ActivityIdFormat.W3C).Start();

        await Handle(new InvalidDataException("Unexpected error"));

        TraceIdOf(await GetProblem()).Should().Be(activity.TraceId.ToHexString());
    }

    [Test]
    public async Task TryHandleAsync_WithoutActiveTrace_ReturnsRequestIdentifier()
    {
        _httpContext.TraceIdentifier = "0HN-REQUEST";

        await Handle(new InvalidDataException("Unexpected error"));

        TraceIdOf(await GetProblem()).Should().Be("0HN-REQUEST");
    }

    [Test]
    public async Task TryHandleAsync_ServerError_LogsTheExceptionWithItsStackTrace()
    {
        var exception = new InvalidDataException("Unexpected error");

        await Handle(exception);

        _loggerMock.Verify(
            logger => logger.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()
            ),
            Times.Once
        );
    }

    private static string? TraceIdOf(ProblemDetails problem) =>
        problem.Extensions.TryGetValue(ErrorTrace.ExtensionName, out var value) ? value?.ToString() : null;

    private async Task<string> ReadBody()
    {
        _httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(_httpContext.Response.Body, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }

    private async Task<ProblemDetails> GetProblem() =>
        JsonSerializer.Deserialize<ProblemDetails>(await ReadBody())!;

    private async Task Handle(Exception exception)
    {
        var handler = new ExceptionHandler(
            _loggerMock.Object,
            _services.GetRequiredService<IProblemDetailsService>()
        );

        var handled = await handler.TryHandleAsync(_httpContext, exception, CancellationToken.None);

        handled.Should().BeTrue();
    }
}
