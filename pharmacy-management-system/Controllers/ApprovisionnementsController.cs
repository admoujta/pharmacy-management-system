using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers
{
    public class ApprovisionnementsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ApprovisionnementService _service;

        public ApprovisionnementsController(
            ApplicationDbContext context,
            ApprovisionnementService service)
        {
            _context = context;
            _service = service;
        }

        // GET: Approvisionnements
        public async Task<IActionResult> Index()
        {
            var approvisionnements = await _context.Approvisionnements
                .Include(a => a.Fournisseur)
                .Include(a => a.Utilisateur)
                .Include(a => a.Lignes)
                .OrderByDescending(a => a.DateApprovisionnement)
                .ToListAsync();

            return View(approvisionnements);
        }

        // GET: Approvisionnements/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var approvisionnement = await ChargerAsync(id);

            if (approvisionnement == null)
                return NotFound();

            return View(approvisionnement);
        }

        // GET: Approvisionnements/Create
        public async Task<IActionResult> Create()
        {
            await ChargerListesAsync();

            var model = new ApprovisionnementViewModel();

            model.Lignes.Add(
                new LigneApprovisionnementViewModel());

            return View(model);
        }

        // POST: Approvisionnements/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ApprovisionnementViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    int id = await _service.CreerAsync(model);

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

        // GET: Approvisionnements/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var approvisionnement = await ChargerAsync(id);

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
                    .Select(l => new LigneApprovisionnementViewModel
                    {
                        IdLot = l.IdLot,
                        Quantite = l.Quantite,
                        PrixAchat = l.PrixAchat
                    }).ToList()
            };

            await ChargerListesAsync(model);

            return View(model);
        }

        // POST: Approvisionnements/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ApprovisionnementViewModel model)
        {
            if (id != model.IdApprovisionnement)
                return NotFound();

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

        // POST: Approvisionnements/Valider/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Valider(int id)
        {
            try
            {
                await _service.ValiderAsync(id);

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
                    "Erreur lors de l'enregistrement en base.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Approvisionnements/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var approvisionnement = await ChargerAsync(id);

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

        // POST: Approvisionnements/Delete/5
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

        private async Task<Approvisionnement?> ChargerAsync(int id)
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
            ApprovisionnementViewModel? model = null)
        {
            var fournisseurs = await _context.Fournisseurs
                .OrderBy(f => f.Nom)
                .ToListAsync();

            ViewData["IdFournisseur"] = new SelectList(
                fournisseurs,
                "IdFournisseur",
                "Nom",
                model?.IdFournisseur);

            var utilisateurs = await _context.Utilisateurs
                .Where(u => u.Statut == "Actif")
                .Select(u => new
                {
                    u.IdUtilisateur,
                    NomComplet = u.Nom + " " + u.Prenom
                })
                .ToListAsync();

            ViewData["IdUtilisateur"] = new SelectList(
                utilisateurs,
                "IdUtilisateur",
                "NomComplet",
                model?.IdUtilisateur);

            var lots = await _context.Lots
                .Where(l => l.DatePeremption >= DateTime.Today)
                .Select(l => new
                {
                    l.IdLot,
                    Libelle = l.NumeroLot + " - " + l.Medicament.Nom
                })
                .ToListAsync();

            ViewBag.Lots = new SelectList(
                lots,
                "IdLot",
                "Libelle");
        }
    }
}