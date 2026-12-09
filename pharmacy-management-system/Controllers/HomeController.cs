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
public sealed class HomeController(ApplicationDbContext db, DashboardService dashboard, InventoryService inventory,
    CurrentUserService user) : Controller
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
    public async Task<IActionResult> Notifications(int jours = 30, int page = 1, string? etat = null)
    {
        jours = jours is 30 or 60 or 90 ? jours : 30;
        ViewBag.Jours = jours;
        ViewBag.Etat = etat;
        page = Math.Clamp(page, 1, int.MaxValue / 24 - 1);
        var alerts = await inventory.AlertsAsync(DateTime.Today, jours, 25, (page - 1) * 24, user.GetUserId(), etat,
            includeStock: CanManageStock, includePayments: true);
        ViewBag.Page = page;
        ViewBag.HasNext = alerts.Count > 24;
        return View(alerts.Take(24).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> NotificationEtat(string? cle, bool lu, int jours = 30, string? etat = null, int page = 1)
    {
        if (!ModelState.IsValid || cle?.Length > 120 || (!lu && cle is null))
            return BadRequest();
        jours = jours is 30 or 60 or 90 ? jours : 30;
        await inventory.LireAsync(user.GetUserId(), jours, cle, lu, includeStock: CanManageStock, includePayments: true);
        return RedirectToAction(nameof(Notifications), new { jours, etat, page = cle is null ? 1 : page });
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
            results.AddRange(await db.Categories.AsNoTracking().Where(category => category.Libelle.Contains(q))
                .OrderBy(category => category.Libelle).ThenBy(category => category.IdCategorie).Take(10)
                .Select(category => new GlobalSearchResult("Categories", category.IdCategorie, category.Libelle, null)).ToListAsync());
            if (number > 0)
            {
                results.AddRange(await db.Approvisionnements.AsNoTracking().Where(order => order.IdApprovisionnement == number)
                    .Select(order => new GlobalSearchResult("Approvisionnements", order.IdApprovisionnement,
                        "Approvisionnement #" + order.IdApprovisionnement, order.Fournisseur.Nom)).ToListAsync());
            }
        }
        if (User.IsInRole(RoleNames.Administrateur))
        {
            results.AddRange(await db.Utilisateurs.AsNoTracking()
                .Where(user => (user.Prenom + " " + user.Nom).Contains(q) || user.Email.Contains(q))
                .OrderBy(user => user.Nom).ThenBy(user => user.IdUtilisateur).Take(10)
                .Select(user => new GlobalSearchResult("Utilisateurs", user.IdUtilisateur, user.Prenom + " " + user.Nom, user.Email)).ToListAsync());
            results.AddRange(await db.Roles.AsNoTracking().Where(role => role.NomRole.Contains(q))
                .OrderBy(role => role.NomRole).ThenBy(role => role.IdRole).Take(10)
                .Select(role => new GlobalSearchResult("Roles", role.IdRole, role.NomRole, null)).ToListAsync());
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
