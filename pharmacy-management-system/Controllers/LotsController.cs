using Microsoft.AspNetCore.Mvc;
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
        public async Task<IActionResult> Index()
        {
            var lots = await _context.Lots
                .Include(l => l.Medicament)
                .ToListAsync();

            return View(lots);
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
            [Bind("NumeroLot,DatePeremption,QuantiteStock,IdMedicament")]
            Lot lot)
        {
            await ValiderLot(lot);

            if (ModelState.IsValid)
            {
                lot.QuantiteStock = 0;
                _context.Lots.Add(lot);
                await _context.SaveChangesAsync();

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
            [Bind("IdLot,NumeroLot,DatePeremption,QuantiteStock,IdMedicament")]
            Lot lot)
        {
            if (id != lot.IdLot)
                return NotFound();

            await ValiderLot(lot);

            if (ModelState.IsValid)
            {
                try
                {
                    var existant = await _context.Lots.FindAsync(id);
                    if (existant == null)
                        return NotFound();

                    existant.NumeroLot = lot.NumeroLot;
                    existant.DatePeremption = lot.DatePeremption;
                    existant.IdMedicament = lot.IdMedicament;
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LotExists(lot.IdLot))
                        return NotFound();

                    throw;
                }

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
            var lot = await _context.Lots
                .Include(l => l.Medicament)
                .FirstOrDefaultAsync(l => l.IdLot == id);

            if (lot == null)
                return NotFound();

            bool utiliseDansVente = await _context.LignesVente
                .AnyAsync(l => l.IdLot == id);

            bool utiliseDansApprovisionnement =
                await _context.LignesApprovisionnement
                .AnyAsync(l => l.IdLot == id);

            if (utiliseDansVente || utiliseDansApprovisionnement)
            {
                ModelState.AddModelError("",
                    "Impossible de supprimer un lot utilisé dans une transaction.");

                return View("Delete", lot);
            }

            _context.Lots.Remove(lot);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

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
