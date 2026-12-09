using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;
using pharmacy_management_system.Security;

namespace pharmacy_management_system.Controllers
{
    [Authorize(Roles = RoleNames.GestionStock)]
    public class ApprovisionnementsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ApprovisionnementService _service;
        private readonly CurrentUserService _currentUser;

        public ApprovisionnementsController(
            ApplicationDbContext context,
            ApprovisionnementService service,
            CurrentUserService currentUser)
        {
            _context = context;
            _service = service;
            _currentUser = currentUser;
        }

        public async Task<IActionResult> Index([FromQuery] ListQuery options)
        {
            IQueryable<Approvisionnement> query = _context.Approvisionnements.AsNoTracking().Include(a => a.Fournisseur).Include(a => a.Utilisateur).Include(a => a.Lignes);
            var q = options.Search;
            var number = int.TryParse(q.TrimStart('#'), out var parsed) && parsed > 0 ? parsed : 0;
            if (q.Length > 0)
                query = query.Where(m => m.IdApprovisionnement == number || m.Fournisseur.Nom.Contains(q) || (m.Utilisateur.Nom + " " + m.Utilisateur.Prenom).Contains(q));

            if (options.Filtre is "Valide" or "En attente")
                query = query.Where(m => m.Statut == options.Filtre);

            return await this.ListViewAsync(query.SortBy(m => m.DateApprovisionnement, m => m.IdApprovisionnement, !options.Reverse), options);
        }

        public async Task<IActionResult> Details(int id)
        {
            var approvisionnement =
                await ChargerAsync(id);

            if (approvisionnement == null)
                return NotFound();

            return View(approvisionnement);
        }

        // CREATION GET
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new ApprovisionnementViewModel
            {
                IdUtilisateur = _currentUser.GetUserId()
            };

            model.Lignes.Add(
                new LigneApprovisionnementViewModel());

            await ChargerListesAsync(model);

            return View(model);
        }

        // CREATION POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ApprovisionnementViewModel model)
        {
            model.IdUtilisateur = _currentUser.GetUserId();

            if (ModelState.IsValid)
            {
                try
                {
                    int id =
                        await _service.CreerAsync(model);

                    TempData["Success"] =
                        "Approvisionnement créé avec succès.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            await ChargerListesAsync(model);

            return View(model);
        }

        // MODIFICATION GET
        public async Task<IActionResult> Edit(int id)
        {
            var approvisionnement =
                await ChargerAsync(id);

            if (approvisionnement == null)
                return NotFound();

            if (approvisionnement.Statut != "En attente")
            {
                TempData["Error"] =
                    "Cet approvisionnement ne peut plus être modifié.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            var model = new ApprovisionnementViewModel
            {
                IdApprovisionnement =
                    approvisionnement.IdApprovisionnement,

                DateApprovisionnement =
                    approvisionnement.DateApprovisionnement,

                IdFournisseur =
                    approvisionnement.IdFournisseur,

                IdUtilisateur =
                    approvisionnement.IdUtilisateur,

                Statut = approvisionnement.Statut,

                Lignes = approvisionnement.Lignes
                    .Select(l =>
                        new LigneApprovisionnementViewModel
                        {
                            IdLot = l.IdLot,
                            Quantite = l.Quantite,
                            PrixAchat = l.PrixAchat
                        }).ToList()
            };

            await ChargerListesAsync(model);

            return View(model);
        }

        // MODIFICATION POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ApprovisionnementViewModel model)
        {
            if (id != model.IdApprovisionnement)
                return NotFound();

            var approvisionnement =
                await _context.Approvisionnements
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a =>
                        a.IdApprovisionnement == id);

            if (approvisionnement == null)
                return NotFound();

            // Conserver l'auteur initial
            model.IdUtilisateur =
                approvisionnement.IdUtilisateur;

            if (ModelState.IsValid)
            {
                try
                {
                    await _service.ModifierAsync(id, model);

                    TempData["Success"] =
                        "Approvisionnement modifié avec succès.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            await ChargerListesAsync(model);

            return View(model);
        }

        // VALIDATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Valider(int id)
        {
            try
            {
                await _service.ValiderAsync(id, _currentUser.GetEmployee());

                TempData["Success"] =
                    "Approvisionnement validé. Stock mis à jour.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (OverflowException)
            {
                TempData["Error"] =
                    "La capacité maximale du stock est dépassée.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Erreur lors de l'enregistrement.";
            }

            return RedirectToAction(
                nameof(Details), new { id });
        }

        public async Task<IActionResult> Delete(int id)
        {
            var approvisionnement =
                await ChargerAsync(id);

            if (approvisionnement == null)
                return NotFound();

            if (approvisionnement.Statut != "En attente")
            {
                TempData["Error"] =
                    "Impossible de supprimer un approvisionnement validé.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            return View(approvisionnement);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _service.SupprimerAsync(id);

                TempData["Success"] =
                    "Approvisionnement supprimé.";

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;

                return RedirectToAction(
                    nameof(Details), new { id });
            }
        }

        private async Task<Approvisionnement?>
            ChargerAsync(int id)
        {
            return await _context.Approvisionnements
                .AsNoTracking()
                .Include(a => a.Fournisseur)
                .Include(a => a.Utilisateur)
                .Include(a => a.Lignes)
                    .ThenInclude(l => l.Lot)
                    .ThenInclude(l => l.Medicament)
                .FirstOrDefaultAsync(a =>
                    a.IdApprovisionnement == id);
        }

        private async Task ChargerListesAsync(
            ApprovisionnementViewModel model)
        {
            var fournisseurs = await _context.Fournisseurs
                .OrderBy(f => f.Nom)
                .ToListAsync();

            ViewData["IdFournisseur"] = new SelectList(
                fournisseurs,
                "IdFournisseur",
                "Nom",
                model.IdFournisseur);

            ViewBag.UtilisateurConnecte =
                _currentUser.GetUserName();

            var lots = await _context.Lots
                .Where(l =>
                    l.DatePeremption >= DateTime.Today)
                .Select(l => new
                {
                    l.IdLot,
                    Libelle =
                        l.NumeroLot + " - " +
                        l.Medicament.Nom
                })
                .ToListAsync();

            ViewBag.Lots = new SelectList(
                lots,
                "IdLot",
                "Libelle");
        }
    }
}
