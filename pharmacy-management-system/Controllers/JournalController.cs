using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers;

[Authorize(Policy = "AdminOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class JournalController(ApplicationDbContext db) : Controller
{
    public Task<IActionResult> Index([FromQuery] ListQuery options)
    {
        var query = db.JournalAudit.AsNoTracking();
        if (options.Search is { Length: > 0 } q)
            query = query.Where(row => row.Cible.Contains(q) || row.Employe.Contains(q) ||
                row.Action.Contains(q) || row.Reference == q);
        return this.ListViewAsync(query.OrderByDescending(row => row.DateUtc).ThenByDescending(row => row.Id), options);
    }
}
