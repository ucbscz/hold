using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Shared.Observability;

public sealed class ExceptionHandler : IExceptionHandler
{
    private const string InternalError = "Error interno del servidor. Por favor intenta de nuevo más tarde.";
    private const string ConflictError = "Conflicto al guardar: registro duplicado o restricción violada";

    private readonly ILogger<ExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetails;

    public ExceptionHandler(ILogger<ExceptionHandler> logger, IProblemDetailsService problemDetails)
    {
        _logger = logger;
        _problemDetails = problemDetails;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var (statusCode, detail) = MapException(exception);
        LogException(exception, statusCode, ErrorTrace.Of(httpContext));

        httpContext.Response.StatusCode = statusCode;
        await _problemDetails.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = { Status = statusCode, Detail = detail },
            }
        );

        return true;
    }

    private static (int StatusCode, string Detail) MapException(Exception exception) =>
        exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
            DbUpdateException { InnerException: PostgresException postgresException }
                when IsConstraintViolation(postgresException.SqlState) => (StatusCodes.Status409Conflict, ConflictError),
            DbUpdateException { InnerException: PostgresException } => (StatusCodes.Status500InternalServerError, InternalError),
            DbUpdateException => (StatusCodes.Status409Conflict, ConflictError),
            ArgumentException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            _ => (StatusCodes.Status500InternalServerError, InternalError),
        };

    private static bool IsConstraintViolation(string sqlState) =>
        sqlState
            is PostgresErrorCodes.UniqueViolation
                or PostgresErrorCodes.ForeignKeyViolation
                or PostgresErrorCodes.CheckViolation
                or PostgresErrorCodes.NotNullViolation;

    private void LogException(Exception exception, int statusCode, string traceId)
    {
        if (statusCode >= StatusCodes.Status500InternalServerError)
            _logger.UnhandledException(exception, exception.GetType().Name, traceId);
        else
            _logger.HandledException(exception.GetType().Name, traceId);
    }
}
