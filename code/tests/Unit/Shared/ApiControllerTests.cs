using System.Security.Claims;
using Ardalis.Result;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Tests.Unit.Shared;

[TestFixture]
internal class ApiControllerTests
{
    private TestController _controller = null!;

    [SetUp]
    public void SetUp() => _controller = new TestController();

    [TestCase(ResultStatus.NotFound, StatusCodes.Status404NotFound)]
    [TestCase(ResultStatus.Unauthorized, StatusCodes.Status401Unauthorized)]
    [TestCase(ResultStatus.Forbidden, StatusCodes.Status403Forbidden)]
    [TestCase(ResultStatus.Error, StatusCodes.Status400BadRequest)]
    [TestCase(ResultStatus.Conflict, StatusCodes.Status400BadRequest)]
    public void ToResponse_Failure_MapsStatusAndErrors(ResultStatus status, int expected)
    {
        var response = (ObjectResult)_controller.Respond(Failure(status));

        response.StatusCode.Should().Be(expected);
        var body = (Response<object>)response.Value!;
        body.Status.Should().Be(expected);
        body.Errors.Should().Equal("fallo");
    }

    [TestCase(ResultStatus.Ok)]
    [TestCase(ResultStatus.Created)]
    public void ToResponse_Success_ReturnsValue(ResultStatus status)
    {
        var result = status == ResultStatus.Ok ? Result<string>.Success("dato") : Result<string>.Created("dato");

        var response = (OkObjectResult)_controller.Respond(result);

        ((Response<string>)response.Value!).Should().BeEquivalentTo(new Response<string> { Status = 200, Value = "dato" });
    }

    [Test]
    public void ToResponse_Invalid_ExposesValidationErrors()
    {
        var result = Result<string>.Invalid(new Ardalis.Result.ValidationError { Identifier = "Nombre", ErrorMessage = "Requerido" });

        var response = (BadRequestObjectResult)_controller.Respond(result);

        var body = (Response<object>)response.Value!;
        body.Status.Should().Be(400);
        body.Errors.Should().Equal("Requerido");
        body.ValidationErrors.Should().ContainSingle(error =>
            error.PropertyName == "Nombre" && error.Description == "Requerido");
    }

    [Test]
    public void ToCreatedResponse_Success_ReturnsCreatedAtAction()
    {
        var response = (CreatedAtActionResult)_controller.Created(Result<string>.Success("dato"));

        response.ActionName.Should().Be("Get");
        ((Response<string>)response.Value!).Status.Should().Be(201);
    }

    [Test]
    public void ToCreatedResponse_Failure_UsesErrorResponse() =>
        _controller.Created(Result<string>.NotFound("fallo")).Should().BeOfType<NotFoundObjectResult>();

    [Test]
    public void ToDeleteResponse_MapsOutcome()
    {
        _controller.Delete(Result<object>.Success(null!)).Should().BeOfType<NoContentResult>();
        _controller.Delete(Result<object>.NotFound("fallo")).Should().BeOfType<NotFoundObjectResult>();
        _controller.Delete(Result<object>.Error("fallo")).Should().BeOfType<BadRequestObjectResult>();
    }

    [Test]
    public void CurrentCarnet_ReadsAuthenticatedNameOrEmpty()
    {
        _controller.Carnet.Should().BeEmpty();

        _controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.Name, "1234567")], "test")
        );

        _controller.Carnet.Should().Be("1234567");
    }

    private static Result<string> Failure(ResultStatus status) =>
        status switch
        {
            ResultStatus.NotFound => Result<string>.NotFound("fallo"),
            ResultStatus.Unauthorized => Result<string>.Unauthorized("fallo"),
            ResultStatus.Forbidden => Result<string>.Forbidden("fallo"),
            ResultStatus.Conflict => Result<string>.Conflict("fallo"),
            _ => Result<string>.Error("fallo"),
        };

    private sealed class TestController : ApiController
    {
        public TestController() =>
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        public string Carnet => CurrentCarnet;

        public IActionResult Respond(Result<string> result) => ToResponse(result);

        public IActionResult Created(Result<string> result) => ToCreatedResponse(result, "Get", new { id = 1 });

        public IActionResult Delete(Result<object> result) => ToDeleteResponse(result);
    }
}
