using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers;

[Authorize(Policy = "AdminOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SauvegardesController(ApplicationDbContext db, DatabaseBackups backups, AuthService auth, CurrentUserService user) : Controller
{
    public Task<IActionResult> Index([FromQuery] ListQuery options)
    {
        ViewBag.Configured = backups.Configured;
        return this.ListViewAsync(db.Sauvegardes.AsNoTracking().OrderByDescending(row => row.Id), options);
    }

    [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
    public async Task<IActionResult> Create(string? motDePasse)
    {
        var employee = user.GetEmployee();
        var email = await db.Utilisateurs.Where(item => item.IdUtilisateur == employee.Id).Select(item => item.Email).SingleOrDefaultAsync();
        if (motDePasse is null || motDePasse.Length > 128 || email is null || (await auth.AuthentifierAsync(email, motDePasse))?.IdUtilisateur != employee.Id)
        {
            TempData["Error"] = "Le mot de passe actuel est incorrect.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            if (await backups.RunAsync(employee))
                TempData["Success"] = "Sauvegarde créée et vérifiée par SQL Server.";
            else
                TempData["Error"] = "La sauvegarde a échoué. Consultez le journal du serveur.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch (Microsoft.Data.SqlClient.SqlException) { TempData["Error"] = "Impossible d’accéder au service de sauvegarde SQL Server."; }
        return RedirectToAction(nameof(Index));
    }
}
