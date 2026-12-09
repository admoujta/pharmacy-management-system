using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;
using pharmacy_management_system.Security;
using pharmacy_management_system.Data;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly AuthService _authService;

        private readonly ApplicationDbContext _db;

        public AccountController(AuthService authService, ApplicationDbContext db)
        {
            _authService = authService;
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                return Challenge();

            var profile = await _db.Utilisateurs.AsNoTracking()
                .Where(user => user.IdUtilisateur == id)
                .Select(user => new AccountProfile(user.Prenom + " " + user.Nom,
                    user.Email, user.Telephone, user.Role.NomRole))
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            return profile is null ? NotFound() : View(profile);
        }

        // GET: Account/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;

            return View(new LoginViewModel());
        }

        // POST: Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            var utilisateur =
                await _authService.AuthentifierAsync(
                    model.Email,
                    model.Password);

            if (utilisateur == null)
            {
                ModelState.AddModelError("",
                    "Email ou mot de passe incorrect.");

                return View(model);
            }

            var principal =
                _authService.CreerIdentite(utilisateur);
            await JournaliserSessionAsync("Connexion", utilisateur.IdUtilisateur, principal.Identity?.Name);

            var properties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,

                ExpiresUtc =
                    DateTimeOffset.UtcNow.AddHours(8),

                AllowRefresh = true
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                properties);

            if (!string.IsNullOrEmpty(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        // POST: Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var employeeId))
                await JournaliserSessionAsync("Déconnexion", employeeId, User.Identity?.Name);
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction(nameof(Login));
        }

        private async Task JournaliserSessionAsync(string action, int employeeId, string? employee)
        {
            _db.JournalAudit.Add(new EntreeAudit
            {
                DateUtc = DateTime.UtcNow, EmployeId = employeeId,
                Employe = OperationsLog.Limiter(employee ?? "", 200), Action = action, Cible = "Session",
                Reference = employeeId.ToString(), Requete = OperationsLog.Limiter(HttpContext.TraceIdentifier, 100)
            });
            await _db.SaveChangesAsync(HttpContext.RequestAborted);
        }

        // GET: Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // GET: Account/ChangePassword
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        // POST: Account/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int id))
                return Challenge();

            try
            {
                bool resultat =
                    await _authService.ChangerMotDePasseAsync(
                        id,
                        model.CurrentPassword,
                        model.NewPassword);

                if (!resultat)
                {
                    ModelState.AddModelError("",
                        "Le mot de passe actuel est incorrect.");

                    return View(model);
                }
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);

                return View(model);
            }

            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            TempData["Success"] =
                "Mot de passe modifié. Veuillez vous reconnecter.";

            return RedirectToAction(nameof(Login));
        }
    }
}
