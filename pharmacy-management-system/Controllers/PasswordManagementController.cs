using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.Security;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers
{
    [Authorize(Roles = RoleNames.Administrateur)]
    public class PasswordManagementController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly IPasswordHasher<Utilisateur> _hasher;

        public PasswordManagementController(
            ApplicationDbContext context,
            IPasswordHasher<Utilisateur> hasher)
        {
            _context = context;
            _hasher = hasher;
        }

        // ==========================================
        // FORMULAIRE MOT DE PASSE
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> SetPassword(int id)
        {
            var utilisateur = await _context.Utilisateurs
                .FindAsync(id);

            if (utilisateur == null)
                return NotFound();

            if (EstMonCompte(id))
            {
                return RedirectToAction(
                    "ChangePassword", "Account");
            }

            var model = new SetPasswordViewModel
            {
                IdUtilisateur = utilisateur.IdUtilisateur,

                NomComplet = utilisateur.Prenom +
                    " " + utilisateur.Nom
            };

            return View(model);
        }

        // ==========================================
        // ENREGISTREMENT MOT DE PASSE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetPassword(
            SetPasswordViewModel model)
        {
            var utilisateur = await _context.Utilisateurs
                .FindAsync(model.IdUtilisateur);

            if (utilisateur == null)
                return NotFound();

            if (EstMonCompte(utilisateur.IdUtilisateur))
                return Forbid();

            model.NomComplet =
                utilisateur.Prenom + " " + utilisateur.Nom;

            if (ModelState.IsValid)
            {
                utilisateur.PasswordHash =
                    _hasher.HashPassword(
                        utilisateur,
                        model.Password);

                utilisateur.DoitChangerMotDePasse = true;
                utilisateur.InvaliderSessions();

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Mot de passe enregistré avec succès.";

                return RedirectToAction(
                    "Index", "Utilisateurs");
            }

            model.Password = string.Empty;
            model.ConfirmPassword = string.Empty;

            ModelState.SetModelValue(
                nameof(model.Password), null, null);

            ModelState.SetModelValue(
                nameof(model.ConfirmPassword), null, null);

            return View(model);
        }

        // ==========================================
        // VERIFICATION DU COMPTE CONNECTE
        // ==========================================

        private bool EstMonCompte(int id)
        {
            var identifiant = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(
                identifiant, out int idConnecte)
                && idConnecte == id;
        }
    }
}
