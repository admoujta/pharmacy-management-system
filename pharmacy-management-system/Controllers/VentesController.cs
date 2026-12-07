using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Controllers
{
    public class VentesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly VenteService _service;

        public VentesController(
            ApplicationDbContext context,
            VenteService service)
        {
            _context = context;
            _service = service;
        }

        // GET: Ventes
        public async Task<IActionResult> Index()
        {
            var ventes = await _context.Ventes
                .AsNoTracking()
                .Include(v => v.Client)
                .Include(v => v.Utilisateur)
                .OrderByDescending(v => v.DateVente)
                .ToListAsync();

            return View(ventes);
        }

        // GET: Ventes/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var vente = await ChargerAsync(id);

            if (vente == null)
                return NotFound();

            var paiements = await _context.Paiements
                .AsNoTracking()
                .Where(p => p.IdVente == id)
                .OrderByDescending(p => p.DatePaiement)
                .ToListAsync();

            decimal montantPaye =
                paiements.Sum(p => p.Montant);

            ViewBag.Paiements = paiements;

            ViewBag.MontantPaye = montantPaye;

            ViewBag.ResteAPayer =
                vente.MontantTotal - montantPaye;

            return View(vente);
        }

        // GET: Ventes/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new VenteViewModel();

            model.Lignes.Add(
                new LigneVenteViewModel());

            await ChargerListesAsync(model);

            return View(model);
        }

        // POST: Ventes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            VenteViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    int id = await _service.CreerAsync(model);

                    TempData["Success"] =
                        "Vente enregistrée avec succès.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError("",
                        "Erreur lors de l'enregistrement.");
                }
            }

            await ChargerListesAsync(model);

            return View(model);
        }

        // GET: Ventes/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var vente = await ChargerAsync(id);

            if (vente == null)
                return NotFound();

            if (vente.Statut != "En attente")
            {
                TempData["Error"] =
                    "Cette vente ne peut plus être modifiée.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            var model = new VenteViewModel
            {
                IdVente = vente.IdVente,
                DateVente = vente.DateVente,
                IdUtilisateur = vente.IdUtilisateur,
                IdClient = vente.IdClient,

                Lignes = vente.Lignes.Select(l =>
                    new LigneVenteViewModel
                    {
                        IdLot = l.IdLot,
                        Quantite = l.Quantite
                    }).ToList()
            };

            await ChargerListesAsync(model);

            return View(model);
        }

        // POST: Ventes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            VenteViewModel model)
        {
            if (id != model.IdVente)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    await _service.ModifierAsync(id, model);

                    TempData["Success"] =
                        "Vente modifiée avec succès.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError("",
                        "Erreur lors de la modification.");
                }
            }

            await ChargerListesAsync(model);

            return View(model);
        }

        // POST: Ventes/Valider/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Valider(int id)
        {
            try
            {
                await _service.ValiderAsync(id);

                TempData["Success"] =
                    "Vente validée. Stock mis à jour.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Erreur lors de la validation.";
            }

            return RedirectToAction(
                nameof(Details), new { id });
        }

        // GET: Ventes/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var vente = await ChargerAsync(id);

            if (vente == null)
                return NotFound();

            if (vente.Statut != "En attente")
            {
                TempData["Error"] =
                    "Impossible de supprimer une vente validée.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            return View(vente);
        }

        // POST: Ventes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _service.SupprimerAsync(id);

                TempData["Success"] =
                    "Vente supprimée avec succès.";

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Impossible de supprimer cette vente.";
            }

            return RedirectToAction(
                nameof(Details), new { id });
        }

        // CHARGER UNE VENTE
        private async Task<Vente?> ChargerAsync(int id)
        {
            return await _context.Ventes
                .AsNoTracking()
                .Include(v => v.Client)
                .Include(v => v.Utilisateur)
                .Include(v => v.Lignes)
                    .ThenInclude(l => l.Lot)
                    .ThenInclude(l => l.Medicament)
                .FirstOrDefaultAsync(v => v.IdVente == id);
        }

        // CHARGER LES LISTES DU FORMULAIRE
        private async Task ChargerListesAsync(
            VenteViewModel model)
        {
            var clients = await _context.Clients
                .Select(c => new
                {
                    c.IdClient,
                    NomComplet = c.Nom + " " + c.Prenom
                })
                .OrderBy(c => c.NomComplet)
                .ToListAsync();

            ViewBag.IdClient = new SelectList(
                clients,
                "IdClient",
                "NomComplet",
                model.IdClient);

            var utilisateurs = await _context.Utilisateurs
                .Where(u => u.Statut == "Actif")
                .Select(u => new
                {
                    u.IdUtilisateur,
                    NomComplet = u.Nom + " " + u.Prenom
                })
                .ToListAsync();

            ViewBag.IdUtilisateur = new SelectList(
                utilisateurs,
                "IdUtilisateur",
                "NomComplet",
                model.IdUtilisateur);

            ViewBag.Lots = await _context.Lots
                .AsNoTracking()
                .Include(l => l.Medicament)
                .Where(l =>
                    l.QuantiteStock > 0 &&
                    l.DatePeremption >= DateTime.Today &&
                    l.Medicament.PrixVente > 0)
                .OrderBy(l => l.DatePeremption)
                .ToListAsync();
        }
    }
}