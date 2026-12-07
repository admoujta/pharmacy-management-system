using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;

namespace pharmacy_management_system.Controllers
{
    public class RolesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RolesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Roles
        public async Task<IActionResult> Index()
        {
            return View(await _context.Roles
                .OrderBy(r => r.NomRole)
                .ToListAsync());
        }

        // GET: Roles/Details/5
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

        // GET: Roles/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Roles/Create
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

                return RedirectToAction(nameof(Index));
            }

            return View(role);
        }

        // GET: Roles/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var role = await _context.Roles.FindAsync(id);

            if (role == null)
                return NotFound();

            return View(role);
        }

        // POST: Roles/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdRole,NomRole,Description")] Role role)
        {
            if (id != role.IdRole)
                return NotFound();

            await ValiderRole(role);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(role);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RoleExists(role.IdRole))
                        return NotFound();

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            return View(role);
        }

        // GET: Roles/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.IdRole == id);

            if (role == null)
                return NotFound();

            return View(role);
        }

        // POST: Roles/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var role = await _context.Roles.FindAsync(id);

            if (role == null)
                return NotFound();

            bool roleUtilise = await _context.Utilisateurs
                .AnyAsync(u => u.IdRole == id);

            if (roleUtilise)
            {
                ModelState.AddModelError("",
                    "Impossible de supprimer un rôle attribué à un utilisateur.");

                return View("Delete", role);
            }

            _context.Roles.Remove(role);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool RoleExists(int id)
        {
            return _context.Roles
                .Any(r => r.IdRole == id);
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
                r.NomRole.ToLower() == role.NomRole.ToLower()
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