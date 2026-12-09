using Microsoft.AspNetCore.Mvc;
using System.Data;
using pharmacy_management_system.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;
using Microsoft.AspNetCore.Authorization;
using pharmacy_management_system.Security;

namespace pharmacy_management_system.Controllers
{
    [Authorize(Roles = RoleNames.GestionStock)]
    public class LotsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LotsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Lots
        public async Task<IActionResult> Index([FromQuery] ListQuery options)
        {
            IQueryable<Lot> query = _context.Lots.AsNoTracking().Include(l => l.Medicament);
            var q = options.Search;
            if (q.Length > 0)
                query = query.Where(m => m.NumeroLot.Contains(q) || m.Medicament.Nom.Contains(q) || m.Medicament.CodeBarres.Contains(q));

            var today = DateTime.Today;
            if (options.Filtre == "perimes")
                query = query.Where(l => l.DatePeremption < today && l.QuantiteStock > 0);
            else if (int.TryParse(options.Filtre, out var days) && days is 30 or 60 or 90)
            {
                var cutoff = today.AddDays(days + 1);
                query = query.Where(l => l.DatePeremption >= today && l.DatePeremption < cutoff && l.QuantiteStock > 0);
            }
            else if (options.Filtre == "vides")
                query = query.Where(l => l.QuantiteStock == 0);

            return await this.ListViewAsync(query.SortBy(m => m.DatePeremption, m => m.IdLot, options.Reverse), options);
        }

        // GET: Lots/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var lot = await _context.Lots
                .Include(l => l.Medicament)
                .FirstOrDefaultAsync(l => l.IdLot == id);

            if (lot == null)
                return NotFound();

            return View(lot);
        }

        // GET: Lots/Create
        public IActionResult Create()
        {
            ChargerMedicaments();

            return View();
        }

        // POST: Lots/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("NumeroLot,DatePeremption,IdMedicament")]
            Lot lot)
        {
            await ValiderLot(lot);

            if (ModelState.IsValid)
            {
                lot.QuantiteStock = 0;
                _context.Lots.Add(lot);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Lot ajouté.";
                return RedirectToAction(nameof(Index));
            }

            ChargerMedicaments(lot.IdMedicament);

            return View(lot);
        }

        // GET: Lots/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var lot = await _context.Lots.FindAsync(id);

            if (lot == null)
                return NotFound();

            ChargerMedicaments(lot.IdMedicament);

            return View(lot);
        }

        // POST: Lots/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdLot,NumeroLot,DatePeremption,IdMedicament")]
            Lot lot)
        {
            if (id != lot.IdLot)
                return NotFound();

            await ValiderLot(lot);

            if (ModelState.IsValid)
            {
                try
                {
                    await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                    var existant = await _context.Lots.FindAsync(id);
                    if (existant == null)
                        return NotFound();

                    if (existant.IdMedicament != lot.IdMedicament &&
                        (existant.QuantiteStock > 0 || await UtiliseDansTransactionAsync(id)))
                    {
                        ModelState.AddModelError(nameof(Lot.IdMedicament),
                            "Un lot en stock ou utilisé dans une transaction ne peut pas changer de médicament.");
                        ChargerMedicaments(lot.IdMedicament);
                        return View(lot);
                    }

                    existant.NumeroLot = lot.NumeroLot;
                    existant.DatePeremption = lot.DatePeremption;
                    existant.IdMedicament = lot.IdMedicament;
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LotExists(lot.IdLot))
                        return NotFound();

                    throw;
                }

                TempData["Success"] = "Lot modifié.";
                return RedirectToAction(nameof(Index));
            }

            ChargerMedicaments(lot.IdMedicament);

            return View(lot);
        }

        // GET: Lots/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var lot = await _context.Lots
                .Include(l => l.Medicament)
                .FirstOrDefaultAsync(l => l.IdLot == id);

            if (lot == null)
                return NotFound();

            return View(lot);
        }

        // POST: Lots/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var lot = await _context.Lots
                .Include(l => l.Medicament)
                .FirstOrDefaultAsync(l => l.IdLot == id);

            if (lot == null)
                return NotFound();

            if (lot.QuantiteStock > 0 || await UtiliseDansTransactionAsync(id))
            {
                ModelState.AddModelError("",
                    "Impossible de supprimer un lot en stock ou utilisé dans une transaction.");

                return View("Delete", lot);
            }

            _context.Lots.Remove(lot);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] = "Lot supprimé.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> UtiliseDansTransactionAsync(int id) =>
            await _context.LignesVente.AnyAsync(line => line.IdLot == id) ||
            await _context.LignesApprovisionnement.AnyAsync(line => line.IdLot == id);

        private bool LotExists(int id)
        {
            return _context.Lots.Any(l => l.IdLot == id);
        }

        private void ChargerMedicaments(int? idMedicament = null)
        {
            ViewData["IdMedicament"] = new SelectList(
                _context.Medicaments.OrderBy(m => m.Nom),
                "IdMedicament",
                "Nom",
                idMedicament);
        }

        private async Task ValiderLot(Lot lot)
        {
            ModelState.Remove(nameof(Lot.Medicament));

            if (lot.QuantiteStock < 0)
            {
                ModelState.AddModelError(
                    nameof(Lot.QuantiteStock),
                    "La quantité ne peut pas être négative.");
            }

            if (lot.DatePeremption == default)
            {
                ModelState.AddModelError(
                    nameof(Lot.DatePeremption),
                    "Veuillez renseigner une date de péremption.");
            }

            if (!await _context.Medicaments.AnyAsync(
                m => m.IdMedicament == lot.IdMedicament))
            {
                ModelState.AddModelError(
                    nameof(Lot.IdMedicament),
                    "Veuillez choisir un médicament valide.");
            }
        }
    }
}
