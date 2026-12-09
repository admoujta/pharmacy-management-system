using Microsoft.AspNetCore.Mvc;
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
    public class MedicamentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MedicamentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Medicaments
        public async Task<IActionResult> Index([FromQuery] ListQuery options, [FromServices] pharmacy_management_system.Services.InventoryService inventory)
        {
            var query = inventory.Medicines(DateTime.Today);
            var q = options.Search;
            if (q.Length > 0)
                query = query.Where(m => m.Name.Contains(q) || m.Barcode.Contains(q) || m.Category.Contains(q));

            query = options.Filtre switch
            {
                "alertes" => query.Where(m => m.Units == 0 || m.Units <= m.Threshold),
                "rupture" => query.Where(m => m.Units == 0),
                "faible" => query.Where(m => m.Units > 0 && m.Units <= m.Threshold),
                "disponible" => query.Where(m => m.Units > 0 && m.Units > m.Threshold),
                _ => query
            };

            return await this.ListViewAsync(query.SortBy(m => m.Name, m => m.Id, options.Reverse), options);
        }

        // GET: Medicaments/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var medicament = await _context.Medicaments
                .Include(m => m.Categorie)
                .FirstOrDefaultAsync(m => m.IdMedicament == id);

            if (medicament == null)
                return NotFound();

            return View(medicament);
        }

        // GET: Medicaments/Create
        public IActionResult Create()
        {
            ChargerCategories();
            return View();
        }

        // POST: Medicaments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Nom,CodeBarres,PrixVente,SeuilAlerte,IdCategorie")]
            Medicament medicament)
        {
            ModelState.Remove(nameof(Medicament.Categorie));

            if (!await _context.Categories.AnyAsync(
                c => c.IdCategorie == medicament.IdCategorie))
            {
                ModelState.AddModelError(
                    "IdCategorie", "Veuillez choisir une catégorie valide.");
            }

            if (ModelState.IsValid)
            {
                _context.Medicaments.Add(medicament);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Médicament ajouté.";
                return RedirectToAction(nameof(Index));
            }

            ChargerCategories(medicament.IdCategorie);
            return View(medicament);
        }

        // GET: Medicaments/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var medicament = await _context.Medicaments.FindAsync(id);

            if (medicament == null)
                return NotFound();

            ChargerCategories(medicament.IdCategorie);

            return View(medicament);
        }

        // POST: Medicaments/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdMedicament,Nom,CodeBarres,PrixVente,SeuilAlerte,IdCategorie")]
            Medicament medicament)
        {
            if (id != medicament.IdMedicament)
                return NotFound();

            ModelState.Remove(nameof(Medicament.Categorie));

            if (!await _context.Categories.AnyAsync(
                c => c.IdCategorie == medicament.IdCategorie))
            {
                ModelState.AddModelError(
                    "IdCategorie", "Veuillez choisir une catégorie valide.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(medicament);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MedicamentExists(medicament.IdMedicament))
                        return NotFound();

                    throw;
                }

                TempData["Success"] = "Médicament modifié.";
                return RedirectToAction(nameof(Index));
            }

            ChargerCategories(medicament.IdCategorie);

            return View(medicament);
        }

        // GET: Medicaments/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var medicament = await _context.Medicaments
                .Include(m => m.Categorie)
                .FirstOrDefaultAsync(m => m.IdMedicament == id);

            if (medicament == null)
                return NotFound();

            return View(medicament);
        }

        // POST: Medicaments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var medicament = await _context.Medicaments
                .Include(m => m.Categorie)
                .FirstOrDefaultAsync(m => m.IdMedicament == id);

            if (medicament == null)
                return NotFound();

            bool contientLots = await _context.Lots
                .AnyAsync(l => l.IdMedicament == id);

            if (contientLots)
            {
                ModelState.AddModelError("",
                    "Impossible de supprimer un médicament contenant des lots.");

                return View("Delete", medicament);
            }

            _context.Medicaments.Remove(medicament);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Médicament supprimé.";
            return RedirectToAction(nameof(Index));
        }

        private bool MedicamentExists(int id)
        {
            return _context.Medicaments
                .Any(m => m.IdMedicament == id);
        }

        private void ChargerCategories(int? idCategorie = null)
        {
            ViewData["IdCategorie"] = new SelectList(
                _context.Categories.OrderBy(c => c.Libelle),
                "IdCategorie",
                "Libelle",
                idCategorie);
        }
    }
}
