using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

public sealed class PrestamoReadRepository : IPrestamoConsultas
{
    private const int MaxPageSize = ConsultaPrestamos.MaxPageSize;
    private readonly ApplicationDbContext _dbContext;
    private readonly PrestamoListado _listado;

    public PrestamoReadRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
        _listado = new PrestamoListado(dbContext);
    }

    private IQueryable<PrestamoEntity> Prestamos => _dbContext.Prestamos.AsNoTracking();

    public async Task<Result<List<PrestamoDto>>> GetAll(CancellationToken cancellationToken = default) =>
        Result<List<PrestamoDto>>.Success(
            await GetPage(null, null, 0, MaxPageSize, cancellationToken: cancellationToken)
        );

    public async Task<Result<PrestamoDto>> Get(int id, CancellationToken cancellationToken = default) =>
        Single(await _listado.Load(Prestamos.Where(loan => loan.Id == id), cancellationToken));

    public async Task<Result<PrestamoDto>> GetAuthorized(
        int id,
        string carnet,
        bool isAdmin,
        CancellationToken cancellationToken = default
    )
    {
        var query = Prestamos.Where(loan => loan.Id == id);

        if (!isAdmin)
            query = query.Where(loan => loan.Carnet == carnet);

        return Single(await _listado.Load(query, cancellationToken));
    }

    public async Task<Result<List<PrestamoDto>>> GetHistoryWithDetails(
        string? carnetUsuario,
        EstadoPrestamo? estado,
        int page,
        int pageSize,
        bool? guardado,
        CancellationToken cancellationToken = default
    )
    {
        var safePageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var safePage = Math.Clamp(page, 1, int.MaxValue / safePageSize);
        return Result<List<PrestamoDto>>.Success(
            await GetPage(
                carnetUsuario,
                estado,
                (safePage - 1) * safePageSize,
                safePageSize,
                guardado,
                cancellationToken
            )
        );
    }

    public async Task<List<PrestamoDto>> GetPage(
        string? carnetUsuario,
        EstadoPrestamo? estado,
        int offset,
        int limit,
        bool? guardado = null,
        CancellationToken cancellationToken = default
    )
    {
        var pageIds = await PrestamoOrden.Ids(_dbContext, Filter(carnetUsuario, estado, guardado))
            .Skip(Math.Max(0, offset))
            .Take(Math.Clamp(limit, 1, MaxPageSize))
            .ToListAsync(cancellationToken);

        if (pageIds.Count == 0)
            return [];

        var position = pageIds
            .Select((id, index) => (id, index))
            .ToDictionary(item => item.id, item => item.index);
        var loans = await _listado.Load(Prestamos.Where(loan => pageIds.Contains(loan.Id)), cancellationToken);
        return loans.OrderBy(loan => position[loan.Id!.Value]).ToList();
    }

    private IQueryable<PrestamoEntity> Filter(string? carnetUsuario, EstadoPrestamo? estado, bool? guardado)
    {
        var query = Prestamos;

        if (!string.IsNullOrWhiteSpace(carnetUsuario))
            query = query.Where(loan => loan.Carnet == carnetUsuario);

        if (estado.HasValue)
            query = query.Where(loan => loan.EstadoPrestamo == estado.Value);

        if (guardado.HasValue)
            query = query.Where(loan => loan.Guardado == guardado.Value);

        return query;
    }

    public Task<List<ContractEquipmentData>> GetContractEquipment(
        int prestamoId,
        CancellationToken cancellationToken = default
    ) => (
        from detail in _dbContext.DetallesPrestamos.AsNoTracking()
        join equipment in _dbContext.Equipos.AsNoTracking()
            on detail.IdEquipo equals equipment.Id
        where
            detail.IdPrestamo == prestamoId
            && !detail.EstadoEliminado
            && detail.IdEquipo != null
        orderby equipment.CodigoImt
        select new ContractEquipmentData(
            detail.IdGrupoEquipo,
            equipment.CodigoImt,
            equipment.CodigoUcb,
            equipment.NumeroSerial
        )
    ).ToListAsync(cancellationToken);

    public Task<bool> HasAtrasadoPrestamo(string carnet, CancellationToken cancellationToken = default) =>
        _dbContext.Prestamos.AnyAsync(
            loan =>
                loan.Carnet == carnet
                && loan.EstadoPrestamo == EstadoPrestamo.Atrasado
                && !loan.EstadoEliminado,
            cancellationToken
        );

    private static Result<PrestamoDto> Single(List<PrestamoDto> loans) =>
        loans.FirstOrDefault() is { } loan ? Result<PrestamoDto>.Success(loan) : Result<PrestamoDto>.NotFound();
}
