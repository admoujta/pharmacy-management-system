using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers;

[Authorize(Policy = "SalesManagement")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class FacturesController(ApplicationDbContext db, BillingDocuments billing, CurrentUserService user) : Controller
{
    public Task<IActionResult> Index([FromQuery] ListQuery options)
    {
        var query = db.Factures.AsNoTracking();
        var search = options.Search;
        if (search.Length > 0)
        {
            int.TryParse(search.TrimStart('#'), out var number);
            query = query.Where(row => row.Client.Contains(search) || row.Id == number || row.IdVente == number);
        }
        return this.ListViewAsync(query.SortBy(row => row.Emission, row => row.Id, !options.Reverse), options);
    }

    [HttpPost]
    public async Task<IActionResult> Emettre(int vente)
    {
        try
        {
            var id = await billing.EmettreAsync(vente, user.GetEmployee());
            if (id is null)
                return NotFound();
            TempData["Success"] = "Facture disponible.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (DbUpdateException)
        {
            var id = await db.Factures.Where(row => row.IdVente == vente).Select(row => (int?)row.Id).SingleOrDefaultAsync();
            if (id is not null)
                return RedirectToAction(nameof(Details), new { id });
            TempData["Error"] = "La facture n’a pas été émise. Réessayez.";
            return RedirectToAction("Details", "Ventes", new { id = vente });
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var row = await db.Factures.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
        return row is null ? NotFound() : View(row);
    }

    public async Task<IActionResult> Pdf(int id)
    {
        var row = await db.Factures.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
        return row is null ? NotFound() : File(NovaPdf.Facture(row), "application/pdf", $"Facture-{id:D7}.pdf");
    }

    public async Task<IActionResult> Ticket(int id)
    {
        var sale = await billing.DocumentAsync(id);
        if (sale is null)
            return NotFound();
        return File(NovaPdf.Ticket(sale, await db.BalanceAsync(id, sale.Total)), "application/pdf", $"Ticket-{id}-80mm.pdf");
    }
}
