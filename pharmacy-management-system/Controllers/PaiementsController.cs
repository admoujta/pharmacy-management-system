using Microsoft.AspNetCore.Mvc;
using pharmacy_management_system.Models;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;
using Microsoft.AspNetCore.Authorization;
using pharmacy_management_system.Security;

namespace pharmacy_management_system.Controllers
{
    [Authorize(Roles = RoleNames.GestionCommerciale)]
    public class PaiementsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PaiementService _service;

        public PaiementsController(
            ApplicationDbContext context,
            PaiementService service)
        {
            _context = context;
            _service = service;
        }

        // GET: Paiements
        public async Task<IActionResult> Index([FromQuery] ListQuery options)
        {
            IQueryable<Paiement> query = _context.Paiements.AsNoTracking().Include(p => p.Vente).ThenInclude(v => v.Client);
            var q = options.Search;
            var number = int.TryParse(q.TrimStart('#'), out var parsed) && parsed > 0 ? parsed : 0;
            if (q.Length > 0)
                query = query.Where(m => m.IdPaiement == number || m.IdVente == number || (m.Vente.Client != null && (m.Vente.Client.Nom + " " + m.Vente.Client.Prenom).Contains(q)));

            if (options.Filtre is "Especes" or "Carte" or "Virement")
                query = query.Where(m => m.ModePaiement == options.Filtre);

            ViewData["TotalCollected"] = await query.SumAsync(payment => payment.Montant, HttpContext.RequestAborted);
            return await this.ListViewAsync(query.SortBy(m => m.DatePaiement, m => m.IdPaiement, !options.Reverse), options);
        }

        // GET: Paiements/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var paiement = await _context.Paiements
                .AsNoTracking()
                .Include(p => p.Vente)
                    .ThenInclude(v => v.Client)
                .FirstOrDefaultAsync(p =>
                    p.IdPaiement == id);

            if (paiement == null)
                return NotFound();

            var balance = await _context.BalanceAsync(paiement.IdVente, paiement.Vente.MontantTotal);
            ViewBag.MontantPaye = balance.Encaisse;
            ViewBag.ResteAPayer = balance.Reste;
            ViewBag.MontantNet = balance.Net;

            return View(paiement);
        }

        // GET: Paiements/Create
        [HttpGet]
        public async Task<IActionResult> Create(
            int? idVente)
        {
            var model = new PaiementViewModel();

            if (idVente.HasValue)
            {
                var vente = await _context.Ventes
                    .AsNoTracking()
                    .FirstOrDefaultAsync(v =>
                        v.IdVente == idVente.Value);

                if (vente == null)
                    return NotFound();

                if (vente.Statut != "Valide")
                {
                    TempData["Error"] =
                        "Cette vente doit être validée.";

                    return RedirectToAction(
                        "Details", "Ventes",
                        new { id = idVente.Value });
                }

                decimal reste =
                    await _service.CalculerResteAPayerAsync(
                        idVente.Value);

                if (reste <= 0)
                {
                    TempData["Error"] =
                        "Cette vente est déjà payée.";

                    return RedirectToAction(
                        "Details", "Ventes",
                        new { id = idVente.Value });
                }

                model.IdVente = idVente.Value;
                model.Montant = reste;
            }

            await ChargerVentesAsync();

            return View(model);
        }

        // POST: Paiements/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PaiementViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    int id = await _service.CreerAsync(model);

                    TempData["Success"] =
                        "Paiement enregistré avec succès.";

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
                        "Impossible d'enregistrer le paiement.");
                }
            }

            await ChargerVentesAsync();

            return View(model);
        }

        // CHARGEMENT DES VENTES NON SOLDEES
        private async Task ChargerVentesAsync()
        {
            var ventes = await _context.Positions(_context.Ventes.AsNoTracking().Where(v => v.Statut == "Valide"))
                .Where(v => v.Net > v.Encaisse).OrderByDescending(v => v.Id).ToListAsync();

            ViewBag.Ventes = ventes.Select(v =>
                new VentePaiementOption
                {
                    IdVente = v.Id,
                    Client = v.Client,
                    Total = v.Net,
                    Paye = v.Encaisse
                }).ToList();
        }
    }
}
