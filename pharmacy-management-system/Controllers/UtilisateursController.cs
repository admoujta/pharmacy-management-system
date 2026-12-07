using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;

namespace pharmacy_management_system.Controllers
{
    public class UtilisateursController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UtilisateursController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Utilisateurs
        public async Task<IActionResult> Index()
        {
            var utilisateurs = await _context.Utilisateurs
                .Include(u => u.Role)
                .OrderBy(u => u.Nom)
                .ToListAsync();

            return View(utilisateurs);
        }

        // GET: Utilisateurs/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.IdUtilisateur == id);

            if (utilisateur == null)
                return NotFound();

            return View(utilisateur);
        }

        // GET: Utilisateurs/Create
        public IActionResult Create()
        {
            ChargerRoles();

            return View(new Utilisateur
            {
                Statut = "Actif"
            });
        }

        // POST: Utilisateurs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Nom,Prenom,Email,Telephone,Statut,IdRole")]
            Utilisateur utilisateur)
        {
            await ValiderUtilisateur(utilisateur);

            if (ModelState.IsValid)
            {
                _context.Utilisateurs.Add(utilisateur);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ChargerRoles(utilisateur.IdRole);

            return View(utilisateur);
        }

        // GET: Utilisateurs/Edit/5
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

        // POST: Utilisateurs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdUtilisateur,Nom,Prenom,Email,Telephone,Statut,IdRole")]
            Utilisateur utilisateur)
        {
            if (id != utilisateur.IdUtilisateur)
                return NotFound();

            await ValiderUtilisateur(utilisateur);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(utilisateur);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!UtilisateurExists(utilisateur.IdUtilisateur))
                        return NotFound();

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            ChargerRoles(utilisateur.IdRole);

            return View(utilisateur);
        }

        // GET: Utilisateurs/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.IdUtilisateur == id);

            if (utilisateur == null)
                return NotFound();

            return View(utilisateur);
        }

        // POST: Utilisateurs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.IdUtilisateur == id);

            if (utilisateur == null)
                return NotFound();

            bool utiliseDansVente = await _context.Ventes
                .AnyAsync(v => v.IdUtilisateur == id);

            bool utiliseDansApprovisionnement =
                await _context.Approvisionnements
                    .AnyAsync(a => a.IdUtilisateur == id);

            if (utiliseDansVente || utiliseDansApprovisionnement)
            {
                ModelState.AddModelError("",
                    "Cet utilisateur possède des transactions. " +
                    "Veuillez désactiver son compte au lieu de le supprimer.");

                return View("Delete", utilisateur);
            }

            _context.Utilisateurs.Remove(utilisateur);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool UtilisateurExists(int id)
        {
            return _context.Utilisateurs
                .Any(u => u.IdUtilisateur == id);
        }

        private void ChargerRoles(int? idRole = null)
        {
            ViewData["IdRole"] = new SelectList(
                _context.Roles.OrderBy(r => r.NomRole),
                "IdRole",
                "NomRole",
                idRole);
        }

        private async Task ValiderUtilisateur(Utilisateur utilisateur)
        {
            ModelState.Remove(nameof(Utilisateur.Role));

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
                !new EmailAddressAttribute().IsValid(utilisateur.Email))
            {
                ModelState.AddModelError(
                    nameof(Utilisateur.Email),
                    "Veuillez saisir une adresse email valide.");
            }
            else
            {
                utilisateur.Email = utilisateur.Email
                    .Trim().ToLowerInvariant();

                bool emailExiste = await _context.Utilisateurs
                    .AnyAsync(u =>
                        u.Email.ToLower() == utilisateur.Email &&
                        u.IdUtilisateur != utilisateur.IdUtilisateur);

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