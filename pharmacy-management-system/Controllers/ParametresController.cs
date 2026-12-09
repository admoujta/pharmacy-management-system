using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.Services;

namespace pharmacy_management_system.Controllers;

[Authorize(Policy = "AdminOnly")]
public sealed class ParametresController(ApplicationDbContext db, BillingDocuments billing) : Controller
{
    public async Task<IActionResult> Index() => View(await billing.SettingsAsync());

    [HttpPost]
    public async Task<IActionResult> Index([Bind("Nom,Adresse,Telephone,Courriel,IdentifiantFiscal,PiedFacture")] ParametresPharmacie input)
    {
        if (!ModelState.IsValid)
            return View(input);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await db.Parametres.FindAsync(BillingDocuments.SettingsId);
        if (item is null)
        {
            item = new ParametresPharmacie { Id = BillingDocuments.SettingsId };
            db.Parametres.Add(item);
        }
        item.Nom = input.Nom.Trim();
        item.Adresse = input.Adresse?.Trim();
        item.Telephone = input.Telephone?.Trim();
        item.Courriel = input.Courriel?.Trim();
        item.IdentifiantFiscal = input.IdentifiantFiscal?.Trim();
        item.PiedFacture = input.PiedFacture?.Trim();
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Paramètres enregistrés.";
        return RedirectToAction(nameof(Index));
    }
}
