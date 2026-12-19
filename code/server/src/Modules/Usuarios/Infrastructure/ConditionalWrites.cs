using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace UCB_Hold.Server.Modules.Usuarios.Infrastructure;

internal static class ConditionalWrites
{
    public static async Task<int> UpdateWhere<T>(
        this DbContext dbContext,
        IQueryable<T> rows,
        Expression<Func<SetPropertyCalls<T>, SetPropertyCalls<T>>> setters,
        Action<T> apply,
        CancellationToken cancellationToken
    )
        where T : class
    {
        if (dbContext.Database.IsRelational())
            return await rows.ExecuteUpdateAsync(setters, cancellationToken);

        var tracked = await rows.ToListAsync(cancellationToken);
        tracked.ForEach(apply);
        await dbContext.SaveChangesAsync(cancellationToken);
        return tracked.Count;
    }

    public static async Task DeleteWhere<T>(
        this DbContext dbContext,
        IQueryable<T> rows,
        CancellationToken cancellationToken
    )
        where T : class
    {
        if (dbContext.Database.IsRelational())
            await rows.ExecuteDeleteAsync(cancellationToken);
        else
            dbContext.RemoveRange(rows);
    }
}
