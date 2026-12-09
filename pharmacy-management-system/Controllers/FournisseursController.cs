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
    public class FournisseursController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FournisseursController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Fournisseurs
        public async Task<IActionResult> Index([FromQuery] ListQuery options)
        {
            var query = _context.Fournisseurs.AsNoTracking();
            var q = options.Search;
            if (q.Length > 0)
                query = query.Where(m => m.Nom.Contains(q) || m.Email.Contains(q) || m.Telephone.Contains(q) || m.Adresse.Contains(q));

            if (options.Filtre == "email")
                query = query.Where(m => m.Email != null && m.Email != "");
            else if (options.Filtre == "telephone")
                query = query.Where(m => m.Telephone != null && m.Telephone != "");

            return await this.ListViewAsync(query.SortBy(m => m.Nom, m => m.IdFournisseur, options.Reverse), options);
        }

        // GET: Fournisseurs/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var fournisseur = await _context.Fournisseurs
                .FirstOrDefaultAsync(f => f.IdFournisseur == id);

            if (fournisseur == null)
                return NotFound();

            return View(fournisseur);
        }

        // GET: Fournisseurs/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Fournisseurs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Nom,Telephone,Email,Adresse")]
            Fournisseur fournisseur)
        {
            ValiderFournisseur(fournisseur);

            if (ModelState.IsValid)
            {
                _context.Fournisseurs.Add(fournisseur);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Fournisseur ajouté.";
                return RedirectToAction(nameof(Index));
            }

            return View(fournisseur);
        }

        // GET: Fournisseurs/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var fournisseur = await _context.Fournisseurs.FindAsync(id);

            if (fournisseur == null)
                return NotFound();

            return View(fournisseur);
        }

        // POST: Fournisseurs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdFournisseur,Nom,Telephone,Email,Adresse")]
            Fournisseur fournisseur)
        {
            if (id != fournisseur.IdFournisseur)
                return NotFound();

            ValiderFournisseur(fournisseur);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(fournisseur);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FournisseurExists(fournisseur.IdFournisseur))
                        return NotFound();

                    throw;
                }

                TempData["Success"] = "Fournisseur modifié.";
                return RedirectToAction(nameof(Index));
            }

            return View(fournisseur);
        }

        // GET: Fournisseurs/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var fournisseur = await _context.Fournisseurs
                .FirstOrDefaultAsync(f => f.IdFournisseur == id);

            if (fournisseur == null)
                return NotFound();

            return View(fournisseur);
        }

        // POST: Fournisseurs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var fournisseur = await _context.Fournisseurs.FindAsync(id);

            if (fournisseur == null)
                return NotFound();

            bool utiliseDansApprovisionnement =
                await _context.Approvisionnements
                    .AnyAsync(a => a.IdFournisseur == id);

            if (utiliseDansApprovisionnement)
            {
                ModelState.AddModelError("",
                    "Impossible de supprimer un fournisseur associé à un approvisionnement.");

                return View("Delete", fournisseur);
            }

            _context.Fournisseurs.Remove(fournisseur);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Fournisseur supprimé.";
            return RedirectToAction(nameof(Index));
        }

        private bool FournisseurExists(int id)
        {
            return _context.Fournisseurs
                .Any(f => f.IdFournisseur == id);
        }

        private void ValiderFournisseur(Fournisseur fournisseur)
        {
            if (string.IsNullOrWhiteSpace(fournisseur.Nom))
            {
                ModelState.AddModelError(
                    nameof(Fournisseur.Nom),
                    "Le nom du fournisseur est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(fournisseur.Telephone))
            {
                ModelState.AddModelError(
                    nameof(Fournisseur.Telephone),
                    "Le numéro de téléphone est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(fournisseur.Email) ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                    .IsValid(fournisseur.Email))
            {
                ModelState.AddModelError(
                    nameof(Fournisseur.Email),
                    "Veuillez saisir une adresse email valide.");
            }

            if (string.IsNullOrWhiteSpace(fournisseur.Adresse))
            {
                ModelState.AddModelError(
                    nameof(Fournisseur.Adresse),
                    "L'adresse est obligatoire.");
            }
        }
    }
}
