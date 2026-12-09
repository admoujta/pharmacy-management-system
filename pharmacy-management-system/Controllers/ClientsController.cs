using Microsoft.AspNetCore.Mvc;
using pharmacy_management_system.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using pharmacy_management_system.Models;
using pharmacy_management_system.Data;
using pharmacy_management_system.Security;

namespace pharmacy_management_system.Controllers
{
    [Authorize(Roles = RoleNames.GestionCommerciale)]
    public class ClientsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClientsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Clients
        public async Task<IActionResult> Index([FromQuery] ListQuery options)
        {
            var query = _context.Clients.AsNoTracking();
            var q = options.Search;
            if (q.Length > 0)
                query = query.Where(m => (m.Nom + " " + m.Prenom).Contains(q) || (m.Prenom + " " + m.Nom).Contains(q) || m.Email.Contains(q) || m.Telephone.Contains(q));

            if (options.Filtre == "email")
                query = query.Where(m => m.Email != null && m.Email != "");
            else if (options.Filtre == "telephone")
                query = query.Where(m => m.Telephone != null && m.Telephone != "");

            return await this.ListViewAsync(query.SortBy(m => m.Nom, m => m.IdClient, options.Reverse), options);
        }

        // GET: Clients/Details/5
        [HttpGet]
        public async Task<IActionResult> Achats(int id, int page = 1)
        {
            var client = await _context.Clients.AsNoTracking().SingleOrDefaultAsync(row => row.IdClient == id);
            if (client is null)
                return NotFound();
            var query = _context.Ventes.AsNoTracking().Where(row => row.IdClient == id && row.Statut == "Valide");
            var count = await query.CountAsync();
            var pages = Math.Max(1, (count - 1) / 20 + 1);
            page = Math.Clamp(page, 1, pages);
            ViewBag.PageActuelle = page;
            ViewBag.Pages = pages;
            ViewBag.Achats = await query.OrderByDescending(row => row.DateVente).ThenByDescending(row => row.IdVente)
                .Skip((page - 1) * 20).Take(20).ToListAsync();
            return View(client);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var client = await _context.Clients
                .FirstOrDefaultAsync(c => c.IdClient == id);

            if (client == null)
                return NotFound();

            return View(client);
        }

        // GET: Clients/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Clients/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Nom,Prenom,Telephone,Email")] Client client)
        {
            await ValiderClient(client);

            if (ModelState.IsValid)
            {
                _context.Clients.Add(client);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Client ajouté.";
                return RedirectToAction(nameof(Index));
            }

            return View(client);
        }

        // GET: Clients/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var client = await _context.Clients.FindAsync(id);

            if (client == null)
                return NotFound();

            return View(client);
        }

        // POST: Clients/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdClient,Nom,Prenom,Telephone,Email")]
            Client client)
        {
            if (id != client.IdClient)
                return NotFound();

            await ValiderClient(client);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(client);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ClientExists(client.IdClient))
                        return NotFound();

                    throw;
                }

                TempData["Success"] = "Client modifié.";
                return RedirectToAction(nameof(Index));
            }

            return View(client);
        }

        // GET: Clients/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var client = await _context.Clients
                .FirstOrDefaultAsync(c => c.IdClient == id);

            if (client == null)
                return NotFound();

            return View(client);
        }

        // POST: Clients/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var client = await _context.Clients.FindAsync(id);

            if (client == null)
                return NotFound();

            bool possedeVentes = await _context.Ventes
                .AnyAsync(v => v.IdClient == id);

            if (possedeVentes)
            {
                ModelState.AddModelError("",
                    "Impossible de supprimer un client associé à des ventes.");

                return View("Delete", client);
            }

            _context.Clients.Remove(client);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Client supprimé.";
            return RedirectToAction(nameof(Index));
        }

        private bool ClientExists(int id)
        {
            return _context.Clients
                .Any(c => c.IdClient == id);
        }

        private async Task ValiderClient(Client client)
        {
            if (string.IsNullOrWhiteSpace(client.Nom))
            {
                ModelState.AddModelError(
                    nameof(Client.Nom),
                    "Le nom est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(client.Prenom))
            {
                ModelState.AddModelError(
                    nameof(Client.Prenom),
                    "Le prénom est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(client.Telephone))
            {
                ModelState.AddModelError(
                    nameof(Client.Telephone),
                    "Le numéro de téléphone est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(client.Email) ||
                !new EmailAddressAttribute().IsValid(client.Email))
            {
                ModelState.AddModelError(
                    nameof(Client.Email),
                    "Veuillez saisir une adresse email valide.");
            }
            else
            {
                client.Email = client.Email.Trim().ToLowerInvariant();

                bool emailExiste = await _context.Clients
                    .AnyAsync(c =>
                        c.Email.ToLower() == client.Email &&
                        c.IdClient != client.IdClient);

                if (emailExiste)
                {
                    ModelState.AddModelError(
                        nameof(Client.Email),
                        "Cette adresse email est déjà utilisée.");
                }
            }
        }
    }
}
