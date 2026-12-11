using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace NTA.APPLICATION.Common;

/// <summary>
/// "The rows whose key is in this list", for lists built from the club's data (all leads, the recipients of a list, the
/// flags of a period). NFR pass, 2026-12-07 (HANDOVER 9.33):
///   - up to <see cref="PerIdLimit"/> ids, one SQL parameter per id (EF's default): SQL Server seeks the index and asks for
///     no working memory, which matters on a PC short of memory (a query waiting for memory waits 25 s);
///   - a longer list goes as ONE parameter (EF.Parameter, read with OPENJSON): EF Core 10.0.0 fails on a list of 2,071 to
///     2,100 ids ("Attempted to divide by zero") and every new list size from about a thousand ids costs half a second.
/// Write <c>query.WhereIn(x => x.Key, ids)</c> instead of <c>query.Where(x => ids.Contains(x.Key))</c> whenever the list
/// can grow with the club.
/// </summary>
public static class QueryLists
{
    /// <summary>The longest list sent as one parameter per id.</summary>
    public const int PerIdLimit = 100;

    /// <remarks>
    /// There is deliberately no "not in" twin: SQL Server reads NOT IN over a long JSON list row by row (0.3 s at 1,000 ids,
    /// 1.1 s at 5,000, measured). Load the few candidate rows and leave the list out in memory instead (EventFees.Earlier).
    /// </remarks>
    public static IQueryable<T> WhereIn<T>(this IQueryable<T> query, Expression<Func<T, Guid>> key, IReadOnlyCollection<Guid> ids) =>
        query.Where(Build(key, ids));

    private static readonly MethodInfo Contains = typeof(Enumerable).GetMethods()
        .Single(m => m.Name == nameof(Enumerable.Contains) && m.GetParameters().Length == 2)
        .MakeGenericMethod(typeof(Guid));

    private static readonly MethodInfo AsOneParameter = typeof(EF).GetMethod(nameof(EF.Parameter))!
        .MakeGenericMethod(typeof(IReadOnlyCollection<Guid>));

    /// <summary>Holds the list the way a C# closure does, so EF sends it as a parameter and never writes the ids into the SQL.</summary>
    private sealed class Captured(IReadOnlyCollection<Guid> ids)
    {
        public readonly IReadOnlyCollection<Guid> Ids = ids;
    }

    private static Expression<Func<T, bool>> Build<T>(Expression<Func<T, Guid>> key, IReadOnlyCollection<Guid> ids)
    {
        Expression list = Expression.Field(Expression.Constant(new Captured(ids)), nameof(Captured.Ids));
        if (ids.Count > PerIdLimit) list = Expression.Call(AsOneParameter, list);
        return Expression.Lambda<Func<T, bool>>(Expression.Call(Contains, list, key.Body), key.Parameters);
    }
}
