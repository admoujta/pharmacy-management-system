using Microsoft.AspNetCore.Mvc;
using pharmacy_management_system.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;
using pharmacy_management_system.Security;

namespace pharmacy_management_system.Controllers
{
    [Authorize(Roles = RoleNames.Administrateur)]
    public class RolesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RolesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index([FromQuery] ListQuery options)
        {
            var query = _context.Roles.AsNoTracking();
            var q = options.Search;
            if (q.Length > 0)
                query = query.Where(m => m.NomRole.Contains(q) || (m.Description != null && m.Description.Contains(q)));

            if (options.Filtre == "attribue")
                query = query.Where(m => _context.Utilisateurs.Any(u => u.IdRole == m.IdRole));
            else if (options.Filtre == "libre")
                query = query.Where(m => !_context.Utilisateurs.Any(u => u.IdRole == m.IdRole));

            return await this.ListViewAsync(query.SortBy(m => m.NomRole, m => m.IdRole, options.Reverse), options);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.IdRole == id);

            if (role == null)
                return NotFound();

            return View(role);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("NomRole,Description")] Role role)
        {
            await ValiderRole(role);

            if (ModelState.IsValid)
            {
                _context.Roles.Add(role);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Rôle ajouté.";
                return RedirectToAction(nameof(Index));
            }

            return View(role);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var role = await _context.Roles.FindAsync(id);

            if (role == null)
                return NotFound();

            return View(role);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdRole,NomRole,Description")] Role role)
        {
            if (id != role.IdRole)
                return NotFound();

            var roleExistant = await _context.Roles
                .FindAsync(id);

            if (roleExistant == null)
                return NotFound();

            await ValiderRole(role);

            if (EstRoleSysteme(roleExistant.NomRole) &&
                roleExistant.NomRole != role.NomRole)
            {
                ModelState.AddModelError(
                    nameof(Role.NomRole),
                    "Impossible de renommer un rôle système.");
            }

            if (ModelState.IsValid)
            {
                roleExistant.NomRole = role.NomRole;
                roleExistant.Description = role.Description;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Rôle modifié.";
                return RedirectToAction(nameof(Index));
            }

            return View(role);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.IdRole == id);

            if (role == null)
                return NotFound();

            if (EstRoleSysteme(role.NomRole))
            {
                TempData["Error"] =
                    "Impossible de supprimer un rôle système.";

                return RedirectToAction(nameof(Index));
            }

            return View(role);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var role = await _context.Roles.FindAsync(id);

            if (role == null)
                return NotFound();

            if (EstRoleSysteme(role.NomRole))
            {
                ModelState.AddModelError("",
                    "Impossible de supprimer un rôle système.");

                return View("Delete", role);
            }

            bool roleUtilise = await _context.Utilisateurs
                .AnyAsync(u => u.IdRole == id);

            if (roleUtilise)
            {
                ModelState.AddModelError("",
                    "Ce rôle est attribué à un utilisateur.");

                return View("Delete", role);
            }

            _context.Roles.Remove(role);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Rôle supprimé.";
            return RedirectToAction(nameof(Index));
        }

        private static bool EstRoleSysteme(string nom)
        {
            return string.Equals(
                       nom, RoleNames.Administrateur,
                       StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                       nom, RoleNames.Pharmacien,
                       StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                       nom, RoleNames.Caissier,
                       StringComparison.OrdinalIgnoreCase);
        }

        private async Task ValiderRole(Role role)
        {
            if (string.IsNullOrWhiteSpace(role.NomRole))
            {
                ModelState.AddModelError(
                    nameof(Role.NomRole),
                    "Le nom du rôle est obligatoire.");

                return;
            }

            role.NomRole = role.NomRole.Trim();

            bool existe = await _context.Roles.AnyAsync(r =>
                r.NomRole.ToLower() ==
                    role.NomRole.ToLower()
                && r.IdRole != role.IdRole);

            if (existe)
            {
                ModelState.AddModelError(
                    nameof(Role.NomRole),
                    "Ce rôle existe déjà.");
            }
        }
    }
}
