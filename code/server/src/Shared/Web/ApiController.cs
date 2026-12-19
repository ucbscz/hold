using Ardalis.Result;
using IResult = Ardalis.Result.IResult;
using Microsoft.AspNetCore.Mvc;
using AppValidationError = UCB_Hold.Server.Shared.Kernel.ValidationError;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Shared.Web;

[ApiController]
public abstract class ApiController : ControllerBase
{
    protected string CurrentCarnet => User.Identity?.Name ?? string.Empty;

    protected IActionResult ToResponse<T>(Result<T> result)
        where T : class =>
        result.Status is ResultStatus.Ok or ResultStatus.Created
            ? Ok(new Response<T> { Status = 200, Value = result.Value })
            : ToErrorResponse(result);

    protected IActionResult ToCreatedResponse<T>(
        Result<T> result,
        string actionName,
        object? routeValues
    )
        where T : class
    {
        if (!result.IsSuccess)
            return ToResponse(result);

        return CreatedAtAction(
            actionName,
            routeValues,
            new Response<T> { Status = 201, Value = result.Value }
        );
    }

    protected IActionResult ToDeleteResponse(Result<object> result)
    {
        if (result.IsSuccess)
            return NoContent();

        if (result.IsNotFound())
            return NotFound(Errors(result, StatusCodes.Status404NotFound));

        return BadRequest(Errors(result, StatusCodes.Status400BadRequest));
    }

    private IActionResult ToErrorResponse(IResult result) =>
        result.Status switch
        {
            ResultStatus.NotFound => NotFound(Errors(result, StatusCodes.Status404NotFound)),
            ResultStatus.Unauthorized => Unauthorized(Errors(result, StatusCodes.Status401Unauthorized)),
            ResultStatus.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                Errors(result, StatusCodes.Status403Forbidden)
            ),
            ResultStatus.Invalid => BadRequest(ValidationErrors(result)),
            _ => BadRequest(Errors(result, StatusCodes.Status400BadRequest)),
        };

    private static Response<object> Errors(IResult result, int status) =>
        new() { Status = status, Errors = result.Errors.ToList() };

    private static Response<object> ValidationErrors(IResult result) =>
        new()
        {
            Status = StatusCodes.Status400BadRequest,
            Errors = result.ValidationErrors.Select(e => e.ErrorMessage).ToList(),
            ValidationErrors = result
                .ValidationErrors.Select(e => new AppValidationError
                {
                    PropertyName = e.Identifier,
                    Description = e.ErrorMessage,
                })
                .ToList(),
        };
}
