using Ardalis.Result;
using UCB_Hold.Server.Modules.Prestamos.Application.State;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class PrestamoConsultaService
{
    private const int MaxPageSize = ConsultaPrestamos.MaxPageSize;
    private readonly IPrestamoConsultas _queries;

    public PrestamoConsultaService(IPrestamoConsultas queries) => _queries = queries;

    public Task<Result<List<PrestamoDto>>> Listar(
        ConsultaPrestamos consulta,
        string carnetActual,
        bool puedeGestionar,
        CancellationToken cancellationToken = default
    ) =>
        puedeGestionar
            ? GetFiltered(
                string.IsNullOrWhiteSpace(consulta.Carnet) ? null : consulta.Carnet,
                string.IsNullOrWhiteSpace(consulta.Estado) ? string.Empty : consulta.Estado,
                consulta.Pagina,
                consulta.TamanoPagina,
                consulta.Guardado,
                cancellationToken
            )
            : GetHistory(
                carnetActual,
                consulta.Estado ?? string.Empty,
                consulta.Pagina,
                consulta.TamanoPagina,
                consulta.Guardado,
                cancellationToken
            );

    public async Task<Result<PrestamoDto>> GetAuthorized(
        int id,
        string carnet,
        bool isAdmin,
        CancellationToken cancellationToken = default
    ) => (await _queries.GetAuthorized(id, carnet, isAdmin, cancellationToken)).OrNotFound();

    public async Task<Result<List<PrestamoDto>>> GetHistory(
        string carnetUsuario,
        string estadoPrestamo,
        int page = 1,
        int pageSize = MaxPageSize,
        bool? guardado = null,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrEmpty(carnetUsuario))
            return Result<List<PrestamoDto>>.Error("Carnet requerido");

        return await GetFiltered(carnetUsuario, estadoPrestamo, page, pageSize, guardado, cancellationToken);
    }

    public async Task<Result<List<PrestamoDto>>> GetFiltered(
        string? carnetUsuario,
        string estadoPrestamo,
        int page = 1,
        int pageSize = MaxPageSize,
        bool? guardado = null,
        CancellationToken cancellationToken = default
    )
    {
        EstadoPrestamo? estado = null;

        if (!string.IsNullOrEmpty(estadoPrestamo) && estadoPrestamo != PrestamoState.TodosFiltro)
        {
            estado = PrestamoState.Parse(estadoPrestamo);

            if (!estado.HasValue)
                return Result<List<PrestamoDto>>.Error("Estado préstamo no válido");
        }

        return await _queries.GetHistoryWithDetails(
            carnetUsuario,
            estado,
            page,
            pageSize,
            guardado,
            cancellationToken
        );
    }
}
