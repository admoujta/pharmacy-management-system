using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers;

[Authorize(Policy = "AdminOnly")]
public sealed class DepensesController(ApplicationDbContext db, CurrentUserService user) : Controller
{
    public Task<IActionResult> Index([FromQuery] ListQuery options)
    {
        var query = db.Depenses.AsNoTracking();
        if (options.Search is { Length: > 0 } q)
            query = query.Where(row => row.Libelle.Contains(q) || row.Categorie.Contains(q));
        query = options.Filtre switch
        {
            "active" => query.Where(row => row.Annulation == null),
            "annulee" => query.Where(row => row.Annulation != null),
            _ => query
        };
        return this.ListViewAsync(query.SortBy(row => row.Date, row => row.Id, !options.Reverse), options);
    }

    public IActionResult Create() => View(new ExpenseInput());

    [HttpPost]
    public async Task<IActionResult> Create(ExpenseInput input)
    {
        if (input.Date == default || input.Date.Date > DateTime.Today)
            ModelState.AddModelError(nameof(input.Date), "Saisissez une date antérieure ou égale à aujourd’hui.");
        if (decimal.Round(input.Montant, 2) != input.Montant)
            ModelState.AddModelError(nameof(input.Montant), "Saisissez un montant à deux décimales maximum.");
        if (!ModelState.IsValid)
            return View(input);

        var actor = user.GetEmployee();
        var row = new Depense
        {
            Libelle = input.Libelle.Trim(), Categorie = input.Categorie.Trim(), Montant = input.Montant,
            Date = input.Date.Date, EmployeId = actor.Id, Employe = actor.NomJournal
        };
        db.Depenses.Add(row);
        await db.SaveChangesAsync();
        TempData["Success"] = "Dépense enregistrée.";
        return RedirectToAction(nameof(Details), new { row.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var row = await db.Depenses.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
        return row is null ? NotFound() : View(row);
    }

    [HttpPost]
    public async Task<IActionResult> Annuler(int id, string? motif)
    {
        motif = motif?.Trim();
        if (motif is null || motif.Length is < 1 or > 200)
        {
            TempData["Error"] = "Saisissez un motif de 200 caractères maximum.";
            return RedirectToAction(nameof(Details), new { id });
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var row = await db.Depenses.SingleOrDefaultAsync(item => item.Id == id);
        if (row is null)
            return NotFound();
        if (row.Annulation is null)
        {
            row.Annulation = DateTime.Now;
            row.MotifAnnulation = motif;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = "Dépense annulée.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
