using Ardalis.Result;

namespace UCB_Hold.Server.Shared.Kernel;

public static class ResultadoConsulta
{
    public static Result<T> OrNotFound<T>(this T? value)
        where T : class => value is null ? Result<T>.NotFound() : Result<T>.Success(value);
}
