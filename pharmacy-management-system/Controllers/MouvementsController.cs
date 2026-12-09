using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers;

[Authorize(Policy = "StockManagement")]
public sealed class MouvementsController(ApplicationDbContext db) : Controller
{
    public Task<IActionResult> Index([FromQuery] ListQuery options, int? lot)
    {
        ViewData["Lot"] = lot;
        var query = db.MouvementsStock.AsNoTracking();
        if (lot is { } id)
            query = query.Where(row => row.IdLot == id);
        var search = options.Search;
        if (search.Length > 0)
            query = query.Where(row => row.Produit.Contains(search) || row.Lot.Contains(search) || row.Employe.Contains(search));
        if (options.Filtre is OperationsLog.Vente or OperationsLog.Approvisionnement or OperationsLog.Inventaire or OperationsLog.Quarantaine)
            query = query.Where(row => row.Type == options.Filtre);
        return this.ListViewAsync(query.OrderByDescending(row => row.Date).ThenByDescending(row => row.Id), options);
    }
}
