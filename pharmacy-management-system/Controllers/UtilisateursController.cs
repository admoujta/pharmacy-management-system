using Microsoft.AspNetCore.Mvc;
using pharmacy_management_system.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;
using pharmacy_management_system.Security;

namespace pharmacy_management_system.Controllers
{
    [Authorize(Roles = RoleNames.Administrateur)]
    public class UtilisateursController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UtilisateursController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index([FromQuery] ListQuery options)
        {
            IQueryable<Utilisateur> query = _context.Utilisateurs.AsNoTracking().Include(u => u.Role);
            var q = options.Search;
            if (q.Length > 0)
                query = query.Where(m => (m.Nom + " " + m.Prenom).Contains(q) || (m.Prenom + " " + m.Nom).Contains(q) || m.Email.Contains(q) || m.Role.NomRole.Contains(q));

            if (options.Filtre == "actif")
                query = query.Where(m => m.Statut == "Actif");
            else if (options.Filtre == "inactif")
                query = query.Where(m => m.Statut != "Actif");
            else if (options.Filtre == "mdp")
                query = query.Where(m => m.PasswordHash == null || m.PasswordHash == "");

            return await this.ListViewAsync(query.SortBy(m => m.Nom, m => m.IdUtilisateur, options.Reverse), options);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.IdUtilisateur == id);

            if (utilisateur == null)
                return NotFound();

            return View(utilisateur);
        }

        public IActionResult Create()
        {
            ChargerRoles();

            return View(new Utilisateur
            {
                Statut = "Actif"
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Nom,Prenom,Email,Telephone,Statut,IdRole")]
            Utilisateur utilisateur)
        {
            await ValiderUtilisateur(utilisateur);

            if (ModelState.IsValid)
            {
                utilisateur.PasswordHash = null;

                _context.Utilisateurs.Add(utilisateur);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Utilisateur ajouté.";
                return RedirectToAction(nameof(Index));
            }

            ChargerRoles(utilisateur.IdRole);

            return View(utilisateur);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var utilisateur = await _context.Utilisateurs
                .FindAsync(id);

            if (utilisateur == null)
                return NotFound();

            ChargerRoles(utilisateur.IdRole);

            return View(utilisateur);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdUtilisateur,Nom,Prenom,Email,Telephone,Statut,IdRole")]
            Utilisateur utilisateur)
        {
            if (id != utilisateur.IdUtilisateur)
                return NotFound();

            var utilisateurExistant =
                await _context.Utilisateurs.FindAsync(id);

            if (utilisateurExistant == null)
                return NotFound();

            await ValiderUtilisateur(utilisateur);

            // Protection du compte connecté
            if (EstMonCompte(id))
            {
                if (utilisateur.Statut != "Actif")
                {
                    ModelState.AddModelError(
                        nameof(Utilisateur.Statut),
                        "Vous ne pouvez pas désactiver votre propre compte.");
                }

                if (utilisateur.IdRole !=
                    utilisateurExistant.IdRole)
                {
                    ModelState.AddModelError(
                        nameof(Utilisateur.IdRole),
                        "Vous ne pouvez pas modifier votre propre rôle.");
                }
            }

            if (ModelState.IsValid)
            {
                if (utilisateurExistant.Statut != utilisateur.Statut || utilisateurExistant.IdRole != utilisateur.IdRole)
                    utilisateurExistant.InvaliderSessions();

                utilisateurExistant.Nom =
                    utilisateur.Nom;

                utilisateurExistant.Prenom =
                    utilisateur.Prenom;

                utilisateurExistant.Email =
                    utilisateur.Email;

                utilisateurExistant.Telephone =
                    utilisateur.Telephone;

                utilisateurExistant.Statut =
                    utilisateur.Statut;

                utilisateurExistant.IdRole =
                    utilisateur.IdRole;

                // PasswordHash reste inchangé.

                await _context.SaveChangesAsync();

                TempData["Success"] = "Utilisateur modifié.";
                return RedirectToAction(nameof(Index));
            }

            ChargerRoles(utilisateur.IdRole);

            return View(utilisateur);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            if (EstMonCompte(id.Value))
            {
                TempData["Error"] =
                    "Vous ne pouvez pas supprimer votre propre compte.";

                return RedirectToAction(nameof(Index));
            }

            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.IdUtilisateur == id);

            if (utilisateur == null)
                return NotFound();

            return View(utilisateur);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.IdUtilisateur == id);

            if (utilisateur == null)
                return NotFound();

            if (EstMonCompte(id))
            {
                ModelState.AddModelError("",
                    "Vous ne pouvez pas supprimer votre propre compte.");

                return View("Delete", utilisateur);
            }

            bool utiliseDansVente =
                await _context.Ventes.AnyAsync(v =>
                    v.IdUtilisateur == id);

            bool utiliseDansApprovisionnement =
                await _context.Approvisionnements
                    .AnyAsync(a => a.IdUtilisateur == id);

            if (utiliseDansVente ||
                utiliseDansApprovisionnement)
            {
                ModelState.AddModelError("",
                    "Cet utilisateur possède des transactions. " +
                    "Veuillez désactiver son compte.");

                return View("Delete", utilisateur);
            }

            _context.Utilisateurs.Remove(utilisateur);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Utilisateur supprimé.";
            return RedirectToAction(nameof(Index));
        }

        private bool EstMonCompte(int id)
        {
            var identifiant = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(
                identifiant, out int idConnecte)
                && idConnecte == id;
        }

        private void ChargerRoles(int? idRole = null)
        {
            ViewData["IdRole"] = new SelectList(
                _context.Roles.OrderBy(r => r.NomRole),
                "IdRole",
                "NomRole",
                idRole);
        }

        private async Task ValiderUtilisateur(
            Utilisateur utilisateur)
        {
            ModelState.Remove(nameof(Utilisateur.Role));

            ModelState.Remove(
                nameof(Utilisateur.PasswordHash));

            if (string.IsNullOrWhiteSpace(utilisateur.Nom))
            {
                ModelState.AddModelError(
                    nameof(Utilisateur.Nom),
                    "Le nom est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(utilisateur.Prenom))
            {
                ModelState.AddModelError(
                    nameof(Utilisateur.Prenom),
                    "Le prénom est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(utilisateur.Telephone))
            {
                ModelState.AddModelError(
                    nameof(Utilisateur.Telephone),
                    "Le téléphone est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(utilisateur.Email) ||
                !new EmailAddressAttribute()
                    .IsValid(utilisateur.Email))
            {
                ModelState.AddModelError(
                    nameof(Utilisateur.Email),
                    "Veuillez saisir une adresse email valide.");
            }
            else
            {
                utilisateur.Email = utilisateur.Email
                    .Trim().ToLowerInvariant();

                bool emailExiste =
                    await _context.Utilisateurs.AnyAsync(u =>
                        u.Email.ToLower() == utilisateur.Email &&
                        u.IdUtilisateur !=
                            utilisateur.IdUtilisateur);

                if (emailExiste)
                {
                    ModelState.AddModelError(
                        nameof(Utilisateur.Email),
                        "Cette adresse email est déjà utilisée.");
                }
            }

            if (!await _context.Roles.AnyAsync(
                r => r.IdRole == utilisateur.IdRole))
            {
                ModelState.AddModelError(
                    nameof(Utilisateur.IdRole),
                    "Veuillez sélectionner un rôle valide.");
            }

            if (utilisateur.Statut != "Actif" &&
                utilisateur.Statut != "Inactif")
            {
                ModelState.AddModelError(
                    nameof(Utilisateur.Statut),
                    "Le statut doit être Actif ou Inactif.");
            }
        }
    }
}
