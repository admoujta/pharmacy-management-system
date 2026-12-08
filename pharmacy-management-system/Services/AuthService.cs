using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services
{
    public class AuthService
    {
        private readonly ApplicationDbContext _context;

        private readonly IPasswordHasher<Utilisateur>
            _passwordHasher;

        public AuthService(
            ApplicationDbContext context,
            IPasswordHasher<Utilisateur> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // AUTHENTIFIER UN UTILISATEUR
        public async Task<Utilisateur?> AuthentifierAsync(
            string email,
            string password)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrEmpty(password))
            {
                return null;
            }

            email = email.Trim().ToLowerInvariant();

            var utilisateurs = await _context.Utilisateurs
                .Include(u => u.Role)
                .Where(u => u.Email.ToLower() == email)
                .Take(2)
                .ToListAsync();

            if (utilisateurs.Count != 1)
                return null;

            var utilisateur = utilisateurs[0];

            if (!utilisateur.EstActif())
                return null;

            if (string.IsNullOrEmpty(utilisateur.PasswordHash))
                return null;

            if (string.IsNullOrWhiteSpace(utilisateur.SecurityStamp))
            {
                utilisateur.InvaliderSessions();
                await _context.SaveChangesAsync();
            }

            var resultat =
                _passwordHasher.VerifyHashedPassword(
                    utilisateur,
                    utilisateur.PasswordHash,
                    password);

            if (resultat == PasswordVerificationResult.Failed)
                return null;

            if (resultat ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                utilisateur.PasswordHash =
                    _passwordHasher.HashPassword(
                        utilisateur,
                        password);

                await _context.SaveChangesAsync();
            }

            return utilisateur;
        }

        // CREER L'IDENTITE DE L'UTILISATEUR
        public ClaimsPrincipal CreerIdentite(
            Utilisateur utilisateur)
        {
            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    utilisateur.IdUtilisateur.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    utilisateur.Prenom + " " + utilisateur.Nom),

                new Claim(
                    ClaimTypes.Email,
                    utilisateur.Email),

                new Claim(
                    ClaimTypes.Role,
                    utilisateur.Role.NomRole),

                new Claim(ClaimTypes.Sid, utilisateur.SecurityStamp),

                new Claim(ClaimTypes.Actor,
                    utilisateur.DoitChangerMotDePasse
                        ? bool.TrueString : bool.FalseString)
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            return new ClaimsPrincipal(identity);
        }

        // CHANGER LE MOT DE PASSE
        public async Task<bool> ChangerMotDePasseAsync(
            int idUtilisateur,
            string ancienMotDePasse,
            string nouveauMotDePasse)
        {
            var utilisateur = await _context.Utilisateurs
                .FindAsync(idUtilisateur);

            if (utilisateur == null ||
                !utilisateur.EstActif())
            {
                return false;
            }

            if (string.IsNullOrEmpty(
                utilisateur.PasswordHash))
            {
                return false;
            }

            var resultat =
                _passwordHasher.VerifyHashedPassword(
                    utilisateur,
                    utilisateur.PasswordHash,
                    ancienMotDePasse);

            if (resultat == PasswordVerificationResult.Failed)
                return false;

            if (string.IsNullOrEmpty(nouveauMotDePasse) ||
                nouveauMotDePasse.Length < 12 ||
                nouveauMotDePasse.Length > 128)
            {
                throw new InvalidOperationException(
                    "Le nouveau mot de passe doit contenir " +
                    "entre 12 et 128 caractères.");
            }

            utilisateur.PasswordHash =
                _passwordHasher.HashPassword(
                    utilisateur,
                    nouveauMotDePasse);

            utilisateur.DoitChangerMotDePasse = false;
            utilisateur.InvaliderSessions();

            await _context.SaveChangesAsync();

            return true;
        }
    }
}
