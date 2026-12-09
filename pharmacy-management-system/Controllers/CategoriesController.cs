using Microsoft.AspNetCore.Mvc;
using pharmacy_management_system.ViewModels;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;
using Microsoft.AspNetCore.Authorization;
using pharmacy_management_system.Security;

namespace pharmacy_management_system.Controllers
{
    [Authorize(Roles = RoleNames.GestionStock)]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Categories
        public async Task<IActionResult> Index([FromQuery] ListQuery options)
        {
            var query = _context.Categories.AsNoTracking();
            var q = options.Search;
            if (q.Length > 0)
                query = query.Where(m => m.Libelle.Contains(q) || (m.Description != null && m.Description.Contains(q)));

            if (options.Filtre == "renseignee")
                query = query.Where(m => m.Description != null && m.Description != "");
            else if (options.Filtre == "vide")
                query = query.Where(m => m.Description == null || m.Description == "");

            return await this.ListViewAsync(query.SortBy(m => m.Libelle, m => m.IdCategorie, options.Reverse), options);
        }

        // GET: Categories/Details/1
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var categorie = await _context.Categories
                .FirstOrDefaultAsync(m => m.IdCategorie == id);

            if (categorie == null)
            {
                return NotFound();
            }

            return View(categorie);
        }

        // GET: Categories/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Libelle,Description")] Categorie categorie)
        {
            if (ModelState.IsValid)
            {
                _context.Add(categorie);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Catégorie ajoutée.";
                return RedirectToAction(nameof(Index));
            }

            return View(categorie);
        }

        // GET: Categories/Edit/1
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var categorie = await _context.Categories.FindAsync(id);

            if (categorie == null)
            {
                return NotFound();
            }

            return View(categorie);
        }

        // POST: Categories/Edit/1
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdCategorie,Libelle,Description")] Categorie categorie)
        {
            if (id != categorie.IdCategorie)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(categorie);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CategorieExists(categorie.IdCategorie))
                    {
                        return NotFound();
                    }

                    throw;
                }

                TempData["Success"] = "Catégorie modifiée.";
                return RedirectToAction(nameof(Index));
            }

            return View(categorie);
        }

        // GET: Categories/Delete/1
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var categorie = await _context.Categories
                .FirstOrDefaultAsync(m => m.IdCategorie == id);

            if (categorie == null)
            {
                return NotFound();
            }

            return View(categorie);
        }

        // POST: Categories/Delete/1
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var categorie = await _context.Categories.FindAsync(id);

            if (categorie == null)
            {
                return NotFound();
            }

            bool contientMedicaments = await _context.Medicaments
                .AnyAsync(m => m.IdCategorie == id);

            if (contientMedicaments)
            {
                ModelState.AddModelError("",
                    "Impossible de supprimer une catégorie contenant des médicaments.");

                return View("Delete", categorie);
            }

            _context.Categories.Remove(categorie);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Catégorie supprimée.";
            return RedirectToAction(nameof(Index));
        }

        private bool CategorieExists(int id)
        {
            return _context.Categories
                .Any(e => e.IdCategorie == id);
        }
    }
}
