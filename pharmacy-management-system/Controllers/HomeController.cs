using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.Security;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers;

[Authorize(Roles = RoleNames.GestionCommerciale)]
public sealed class HomeController(ApplicationDbContext db, DashboardService dashboard, InventoryService inventory) : Controller
{
    private bool CanManageStock => User.IsInRole(RoleNames.Administrateur) || User.IsInRole(RoleNames.Pharmacien);

    [HttpGet]
    public async Task<IActionResult> Index(string? periode, DateTime? debut, DateTime? fin)
    {
        var today = DateTime.Today;
        var period = DashboardPeriod.Resolve(periode, debut, fin, today);
        return View(await dashboard.LoadAsync(period, today, CanManageStock));
    }

    [HttpGet]
    public async Task<IActionResult> Notifications(int jours = 30, int page = 1)
    {
        jours = jours is 30 or 60 or 90 ? jours : 30;
        ViewBag.Jours = jours;
        if (!CanManageStock)
            return View(Array.Empty<InventoryAlert>());

        page = Math.Clamp(page, 1, int.MaxValue / 24 - 1);
        var alerts = await inventory.AlertsAsync(DateTime.Today, jours, page * 24 + 1);
        ViewBag.Page = page;
        ViewBag.HasNext = alerts.Count > page * 24;
        return View(alerts.Skip((page - 1) * 24).Take(24).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q)
    {
        q = q?.Trim() ?? "";
        if (q.Length > 100)
            q = q[..100];

        ViewBag.Query = q;
        var results = new List<GlobalSearchResult>();
        if (q.Length == 0)
            return View(results);

        results.AddRange(await db.Clients.AsNoTracking()
            .Where(client => (client.Prenom + " " + client.Nom).Contains(q) || (client.Nom + " " + client.Prenom).Contains(q)
                || client.Email.Contains(q) || client.Telephone.Contains(q))
            .OrderBy(client => client.Nom).ThenBy(client => client.IdClient).Take(10)
            .Select(client => new GlobalSearchResult("Clients", client.IdClient, client.Prenom + " " + client.Nom, client.Email)).ToListAsync());

        if (int.TryParse(q.TrimStart('#'), out var number) && number > 0)
        {
            results.AddRange(await db.Ventes.AsNoTracking().Where(sale => sale.IdVente == number)
                .Select(sale => new GlobalSearchResult("Ventes", sale.IdVente, "Vente #" + sale.IdVente, null)).ToListAsync());
            results.AddRange(await db.Paiements.AsNoTracking().Where(payment => payment.IdPaiement == number)
                .Select(payment => new GlobalSearchResult("Paiements", payment.IdPaiement, "Paiement #" + payment.IdPaiement, null)).ToListAsync());
        }

        if (CanManageStock)
        {
            results.AddRange(await db.Medicaments.AsNoTracking().Where(item => item.Nom.Contains(q) || item.CodeBarres.Contains(q))
                .OrderBy(item => item.Nom).ThenBy(item => item.IdMedicament).Take(10)
                .Select(item => new GlobalSearchResult("Medicaments", item.IdMedicament, item.Nom, item.CodeBarres)).ToListAsync());
            results.AddRange(await db.Lots.AsNoTracking().Where(lot => lot.NumeroLot.Contains(q))
                .OrderBy(lot => lot.NumeroLot).ThenBy(lot => lot.IdLot).Take(10)
                .Select(lot => new GlobalSearchResult("Lots", lot.IdLot, lot.NumeroLot, lot.Medicament.Nom)).ToListAsync());
            results.AddRange(await db.Fournisseurs.AsNoTracking().Where(supplier => supplier.Nom.Contains(q))
                .OrderBy(supplier => supplier.Nom).ThenBy(supplier => supplier.IdFournisseur).Take(10)
                .Select(supplier => new GlobalSearchResult("Fournisseurs", supplier.IdFournisseur, supplier.Nom, supplier.Email)).ToListAsync());
        }
        if (User.IsInRole(RoleNames.Caissier))
        {
            results.AddRange(await db.Medicaments.AsNoTracking().Where(item => item.Nom.Contains(q) || item.CodeBarres.Contains(q))
                .OrderBy(item => item.Nom).ThenBy(item => item.IdMedicament).Take(10)
                .Select(item => new GlobalSearchResult("Caisse", item.IdMedicament, item.Nom, item.CodeBarres)).ToListAsync());
        }

        return View(results);
    }

    [HttpGet]
    public IActionResult Privacy() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
