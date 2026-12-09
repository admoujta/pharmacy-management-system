using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers;

internal static class ListResults
{
    private const int PageSize = 20;

    public static IOrderedQueryable<T> SortBy<T, TKey>(this IQueryable<T> query,
        Expression<Func<T, TKey>> key, Expression<Func<T, int>> id, bool descending)
        => descending ? query.OrderByDescending(key).ThenByDescending(id) : query.OrderBy(key).ThenBy(id);

    public static async Task<IActionResult> ListViewAsync<T>(this Controller controller,
        IOrderedQueryable<T> query, ListQuery options)
    {
        var cancellation = controller.HttpContext.RequestAborted;
        var total = await query.CountAsync(cancellation);
        var pages = Math.Max(1, (total - 1) / PageSize + 1);
        var current = Math.Clamp(options.Page, 1, pages);
        var rows = await query.Skip((current - 1) * PageSize).Take(PageSize).ToListAsync(cancellation);
        controller.ViewData["ListPage"] = new ListPage(options, current, pages, total);
        return controller.View(rows);
    }
}
