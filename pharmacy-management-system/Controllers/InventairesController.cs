using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Security;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers;

[Authorize(Policy = "StockManagement")]
public sealed class InventairesController(ApplicationDbContext db, PhysicalInventoryService service, CurrentUserService user) : Controller
{
    public Task<IActionResult> Index([FromQuery] ListQuery options)
    {
        var query = db.SessionsInventaire.AsNoTracking();
        var q = options.Search;
        if (q.Length > 0)
            query = query.Where(session => session.Libelle.Contains(q));
        if (options.Filtre is "Ouvert" or "Validé" or "Annulé")
            query = query.Where(session => session.Statut == options.Filtre);
        return this.ListViewAsync(query.SortBy(session => session.Ouverture, session => session.Id, !options.Reverse), options);
    }

    public async Task<IActionResult> Create() => View(await db.Medicaments.AsNoTracking().OrderBy(item => item.Nom)
        .Select(item => new SelectListItem(item.Nom, item.IdMedicament.ToString())).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(string libelle, int? medicament)
    {
        if (!ModelState.IsValid)
            return await Create();
        try
        {
            var id = await service.OuvrirAsync(libelle, medicament, user.GetEmployee());
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return await Create();
        }
    }

    public async Task<IActionResult> Details(int id, int page = 1)
    {
        var session = await db.SessionsInventaire.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
        if (session is null)
            return NotFound();

        var rows = db.ComptagesStock.AsNoTracking().Where(row => row.SessionInventaireId == id);
        ViewBag.ACompter = await rows.CountAsync(row => row.Compte == null);
        ViewBag.Ecarts = await rows.CountAsync(row => row.Compte != null && row.Compte != row.Attendu);
        var total = await rows.CountAsync();
        var pages = Math.Max(1, (total - 1) / 25 + 1);
        ViewBag.PageActuelle = Math.Clamp(page, 1, pages);
        ViewBag.Pages = pages;
        session.Comptages = await rows.OrderBy(row => row.Produit).ThenBy(row => row.IdLot)
            .Skip(((int)ViewBag.PageActuelle - 1) * 25).Take(25).ToListAsync();
        return View(session);
    }

    [HttpPost]
    public async Task<IActionResult> Compter(int id, int lot, int? quantite, int page = 1)
    {
        if (!ModelState.IsValid || quantite is null)
        {
            TempData["Error"] = "Saisissez une quantité valide.";
            return RedirectToAction(nameof(Details), new { id, page });
        }
        try
        {
            await service.CompterAsync(id, lot, quantite.Value, user.GetEmployee());
            TempData["Success"] = "Comptage enregistré.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id, page });
    }

    [HttpPost, Authorize(Roles = RoleNames.Administrateur)]
    public async Task<IActionResult> Clore(int id, bool appliquer)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        try
        {
            await service.CloreAsync(id, appliquer, user.GetEmployee());
            TempData["Success"] = appliquer ? "Inventaire validé et écarts appliqués." : "Inventaire annulé.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch (DbUpdateException) { TempData["Error"] = "Une modification concurrente empêche la clôture. Réessayez."; }
        return RedirectToAction(nameof(Details), new { id });
    }
}
