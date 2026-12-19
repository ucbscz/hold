using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Auditoria.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Auditoria.Infrastructure;

internal static class AuditLogQuery
{
    public static IQueryable<AuditLog> Apply(IQueryable<AuditLog> query, AuditLogFilter filter)
    {
        if (filter.Entidad != null)
            query = query.Where(a => a.Entidad == filter.Entidad);
        if (filter.Actor != null)
            query = query.Where(MatchesActor(filter.Actor));
        if (filter.Accion != null)
            query = query.Where(a => a.Accion == filter.Accion);
        if (filter.Busqueda != null)
            query = query.Where(MatchesSearch(filter.Busqueda));
        if (filter.Desde.HasValue)
            query = query.Where(a => a.Timestamp >= filter.Desde.Value);
        if (filter.Hasta.HasValue)
            query = query.Where(a => a.Timestamp <= filter.Hasta.Value);
        return query;
    }

    [SuppressMessage("Globalization", "CA1304", Justification = SqlTranslation.Justification)]
    [SuppressMessage("Globalization", "CA1311", Justification = SqlTranslation.Justification)]
    private static Expression<Func<AuditLog, bool>> MatchesActor(string actor) =>
        a => a.AdminCarnet.ToLower().Contains(actor) || a.AdminNombre.ToLower().Contains(actor);

    private static Expression<Func<AuditLog, bool>> MatchesSearch(AuditSearch search) =>
        search.Day is { } day ? Or(MatchesText(search.Text), InDay(day)) : MatchesText(search.Text);

    [SuppressMessage("Globalization", "CA1304", Justification = SqlTranslation.Justification)]
    [SuppressMessage("Globalization", "CA1311", Justification = SqlTranslation.Justification)]
    private static Expression<Func<AuditLog, bool>> MatchesText(string text) =>
        a => a.AdminCarnet.ToLower().Contains(text)
            || a.AdminNombre.ToLower().Contains(text)
            || a.Accion.ToLower().Contains(text)
            || a.Entidad.ToLower().Contains(text)
            || (a.EntidadId != null && a.EntidadId.ToLower().Contains(text))
            || (a.Detalle != null && a.Detalle.ToLower().Contains(text));

    private static Expression<Func<AuditLog, bool>> InDay(AuditSearchDay day) =>
        a => a.Timestamp >= day.Start && a.Timestamp < day.End;

    private static Expression<Func<AuditLog, bool>> Or(
        Expression<Func<AuditLog, bool>> left,
        Expression<Func<AuditLog, bool>> right
    )
    {
        var parameter = left.Parameters[0];
        var rightBody = ReplacingExpressionVisitor.Replace(right.Parameters[0], parameter, right.Body);
        return Expression.Lambda<Func<AuditLog, bool>>(Expression.OrElse(left.Body, rightBody), parameter);
    }
}
