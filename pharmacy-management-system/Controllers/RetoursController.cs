using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers;

[Authorize(Policy = "AdminOnly")]
public sealed class RetoursController(ApplicationDbContext db, ReturnsService service, CurrentUserService user) : Controller
{
    public Task<IActionResult> Index([FromQuery] ListQuery options)
    {
        var q = options.Search;
        var query = db.RetoursVente.AsNoTracking();
        if (q.Length > 0)
            query = query.Where(row => row.Produit.Contains(q) || row.Lot.Contains(q) || row.Employe.Contains(q));
        if (options.Filtre == "rembourse")
            query = query.Where(row => row.Remboursement > 0);
        return this.ListViewAsync(query.SortBy(row => row.Date, row => row.Id, !options.Reverse), options);
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await db.RetoursVente.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id);
        return item is null ? NotFound() : View(item);
    }

    public async Task<IActionResult> Create(int vente = 0) => await FormulaireAsync(new ReturnInput { Vente = vente });

    [HttpPost]
    public async Task<IActionResult> Create(ReturnInput input)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await service.EnregistrerAsync(input, user.GetEmployee());
                TempData["Success"] = "Retour enregistré. Les articles sont en quarantaine.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
            catch (DbUpdateException) { ModelState.AddModelError("", "Le retour n’a pas été enregistré. Réessayez."); }
        }
        return await FormulaireAsync(input);
    }

    private async Task<IActionResult> FormulaireAsync(ReturnInput input)
    {
        var lines = await db.LignesVente.AsNoTracking()
            .Where(line => line.IdVente == input.Vente && line.Vente.Statut == "Valide")
            .Select(line => new
            {
                line.IdLigneVente, line.Lot.Medicament.Nom, line.Lot.NumeroLot,
                Restant = line.Quantite - db.RetoursVente.Where(row => row.IdLigneVente == line.IdLigneVente).Sum(row => (long)row.Quantite)
            }).Where(line => line.Restant > 0).OrderBy(line => line.Nom).ThenBy(line => line.IdLigneVente)
            .ToListAsync();
        ViewBag.Lignes = lines.Select(line => new SelectListItem($"{line.Nom} · lot {line.NumeroLot} · {line.Restant} retournable(s)", line.IdLigneVente.ToString()));
        ViewBag.HasLines = lines.Count > 0;
        return View("Create", input);
    }
}
