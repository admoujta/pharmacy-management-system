using Microsoft.AspNetCore.Mvc;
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
        public async Task<IActionResult> Index()
        {
            var paiements = await _context.Paiements
                .AsNoTracking()
                .Include(p => p.Vente)
                    .ThenInclude(v => v.Client)
                .OrderByDescending(p => p.DatePaiement)
                .ToListAsync();

            return View(paiements);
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

            ViewBag.MontantPaye =
                await _service.CalculerMontantPayeAsync(
                    paiement.IdVente);

            ViewBag.ResteAPayer =
                paiement.Vente.MontantTotal -
                (decimal)ViewBag.MontantPaye;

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
            var ventes = await _context.Ventes
                .AsNoTracking()
                .Where(v => v.Statut == "Valide")
                .Select(v => new
                {
                    v.IdVente,

                    Total = v.MontantTotal,

                    Paye = _context.Paiements
                        .Where(p => p.IdVente == v.IdVente)
                        .Sum(p => (decimal?)p.Montant) ?? 0m,

                    Client = v.Client == null
                        ? "Client anonyme"
                        : v.Client.Nom + " " + v.Client.Prenom
                })
                .Where(v => v.Total > v.Paye)
                .OrderByDescending(v => v.IdVente)
                .ToListAsync();

            ViewBag.Ventes = ventes.Select(v =>
                new VentePaiementOption
                {
                    IdVente = v.IdVente,
                    Client = v.Client,
                    Total = v.Total,
                    Paye = v.Paye
                }).ToList();
        }
    }
}