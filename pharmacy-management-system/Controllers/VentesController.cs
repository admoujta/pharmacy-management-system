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
    [Authorize(Roles = RoleNames.GestionCommerciale)]
    public class VentesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly VenteService _service;
        private readonly CurrentUserService _currentUser;

        public VentesController(
            ApplicationDbContext context,
            VenteService service,
            CurrentUserService currentUser)
        {
            _context = context;
            _service = service;
            _currentUser = currentUser;
        }

        // LISTE DES VENTES
        public async Task<IActionResult> Index([FromQuery] ListQuery options)
        {
            IQueryable<Vente> query = _context.Ventes.AsNoTracking().Include(v => v.Client).Include(v => v.Utilisateur);
            var q = options.Search;
            var number = int.TryParse(q.TrimStart('#'), out var parsed) && parsed > 0 ? parsed : 0;
            if (q.Length > 0)
                query = query.Where(m => m.IdVente == number || (m.Client != null && (m.Client.Nom + " " + m.Client.Prenom).Contains(q)) || (m.Utilisateur.Nom + " " + m.Utilisateur.Prenom).Contains(q));

            if (options.Filtre is "Valide" or "En attente")
                query = query.Where(m => m.Statut == options.Filtre);

            return await this.ListViewAsync(query.SortBy(m => m.DateVente, m => m.IdVente, !options.Reverse), options);
        }

        // DETAILS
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

            var balance = await _context.BalanceAsync(id, vente.MontantTotal);
            ViewBag.Paiements = paiements;
            ViewBag.MontantPaye = balance.Encaisse;
            ViewBag.ResteAPayer = balance.Reste;
            ViewBag.Balance = balance;
            ViewBag.Facture = await _context.Factures.Where(row => row.IdVente == id).Select(row => (int?)row.Id).SingleOrDefaultAsync();
            ViewBag.Retours = await _context.RetoursVente.AsNoTracking().Where(row => row.IdVente == id)
                .OrderByDescending(row => row.Id).ToListAsync();

            return View(vente);
        }

        [HttpGet]
        public async Task<IActionResult> Receipt(int id, [FromServices] BillingDocuments billing)
        {
            var sale = await ChargerAsync(id);
            if (sale is null || sale.Statut != "Valide")
                return NotFound();

            ViewBag.Balance = await _context.BalanceAsync(id, sale.MontantTotal);
            ViewBag.Pharmacy = await billing.SettingsAsync();
            return View(sale);
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Products(string? q, int? categorie)
        {
            q = q?.Trim();
            if (q is { Length: > 100 })
                q = q[..100];

            var today = DateTime.Today;
            var query = _context.Lots.AsNoTracking()
                .Where(lot => lot.QuantiteStock > 0 && lot.DatePeremption >= today && lot.Medicament.PrixVente > 0);
            var medicines = _context.Medicaments.AsNoTracking().Where(medicine => query.Any(lot => lot.IdMedicament == medicine.IdMedicament));
            if (categorie is > 0)
                medicines = medicines.Where(medicine => medicine.IdCategorie == categorie);
            if (!string.IsNullOrEmpty(q))
                medicines = medicines.Where(medicine => medicine.Nom.Contains(q) || medicine.CodeBarres.Contains(q)
                    || query.Any(lot => lot.IdMedicament == medicine.IdMedicament && lot.NumeroLot.Contains(q)));

            var products = await medicines.OrderByDescending(medicine => medicine.CodeBarres == q)
                .ThenBy(medicine => medicine.Nom).ThenBy(medicine => medicine.IdMedicament).Take(24)
                .Select(medicine => new
                {
                    medicine.Nom, medicine.CodeBarres, medicine.PrixVente,
                    Stock = query.Where(lot => lot.IdMedicament == medicine.IdMedicament).Sum(lot => (long)lot.QuantiteStock),
                    Premier = query.Where(lot => lot.IdMedicament == medicine.IdMedicament)
                        .OrderBy(lot => lot.DatePeremption).ThenBy(lot => lot.IdLot)
                        .Select(lot => new { lot.IdLot, lot.NumeroLot, lot.DatePeremption }).First()
                }).ToListAsync(HttpContext.RequestAborted);
            return Json(products.Select(item => new SaleLot(item.Premier.IdLot, item.Nom, item.CodeBarres,
                item.Premier.NumeroLot, item.Premier.DatePeremption, (int)Math.Min(item.Stock, int.MaxValue), item.PrixVente)));
        }

        // CREATION GET
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new VenteViewModel
            {
                IdUtilisateur = _currentUser.GetUserId()
            };

            await ChargerListesAsync(model);

            return View(model);
        }

        // CREATION POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            VenteViewModel model)
        {
            // Identification automatique côté serveur
            model.IdUtilisateur = _currentUser.GetUserId();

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

        // MODIFICATION GET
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

        // MODIFICATION POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            VenteViewModel model)
        {
            if (id != model.IdVente)
                return NotFound();

            var vente = await _context.Ventes
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.IdVente == id);

            if (vente == null)
                return NotFound();

            // Conserver l'auteur initial
            model.IdUtilisateur = vente.IdUtilisateur;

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

        // VALIDATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Valider(int id)
        {
            try
            {
                await _service.ValiderAsync(id, _currentUser.GetEmployee());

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

        // SUPPRESSION GET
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

        // SUPPRESSION POST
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

            ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking()
                .OrderBy(category => category.Libelle).ThenBy(category => category.IdCategorie)
                .ToListAsync(HttpContext.RequestAborted), "IdCategorie", "Libelle");

            ViewBag.UtilisateurConnecte =
                _currentUser.GetUserName();

            var lotIds = model.Lignes.Select(line => line.IdLot).Distinct().ToArray();
            var lots = lotIds.Length == 0
                ? new Dictionary<int, SaleLot>()
                : await SelectProducts(_context.Lots.AsNoTracking().Where(lot => lotIds.Contains(lot.IdLot)))
                    .ToDictionaryAsync(lot => lot.Id, HttpContext.RequestAborted);
            ViewBag.Cart = model.Lignes.Select(line => new SaleCartLine(
                lots.GetValueOrDefault(line.IdLot) ?? new SaleLot(line.IdLot, "Lot indisponible", "", "", DateTime.Today, 0, 0),
                line.Quantite)).ToList();
        }

        private static IQueryable<SaleLot> SelectProducts(IQueryable<Lot> lots) => lots.Select(lot =>
            new SaleLot(lot.IdLot, lot.Medicament.Nom, lot.Medicament.CodeBarres, lot.NumeroLot, lot.DatePeremption,
                lot.DatePeremption < DateTime.Today || lot.Medicament.PrixVente <= 0 ? 0 : lot.QuantiteStock,
                lot.Medicament.PrixVente));
    }
}
