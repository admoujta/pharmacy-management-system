using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services
{
    public static class AdminInitializer
    {
        public static async Task InitialiserAsync(
            IServiceProvider services)
        {
            using var scope = services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var hasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<Utilisateur>>();

            Console.Write("Email de l'administrateur : ");

            string email = (Console.ReadLine() ?? "")
                .Trim()
                .ToLowerInvariant();

            var comptes = await context.Utilisateurs
                .Include(u => u.Role)
                .Where(u => u.Email.ToLower() == email)
                .Take(2)
                .ToListAsync();

            if (comptes.Count != 1)
            {
                Console.WriteLine(
                    "Compte introuvable ou email duplique.");

                return;
            }

            var utilisateur = comptes[0];

            if (!utilisateur.EstActif() ||
                utilisateur.Role.NomRole != "Administrateur")
            {
                Console.WriteLine(
                    "Le compte doit etre un administrateur actif.");

                return;
            }

            if (!string.IsNullOrEmpty(
                utilisateur.PasswordHash))
            {
                Console.WriteLine(
                    "Ce compte possede deja un mot de passe.");

                return;
            }

            Console.Write("Nouveau mot de passe : ");

            string password = LireMotDePasse();

            Console.Write("Confirmer le mot de passe : ");

            string confirmation = LireMotDePasse();

            if (password.Length < 12 ||
                password.Length > 128 ||
                password != confirmation)
            {
                Console.WriteLine(
                    "Mot de passe invalide ou confirmation incorrecte.");

                return;
            }

            utilisateur.PasswordHash =
                hasher.HashPassword(utilisateur, password);

            await context.SaveChangesAsync();

            Console.WriteLine(
                "Mot de passe administrateur initialise.");
        }

        private static string LireMotDePasse()
        {
            var password = new System.Text.StringBuilder();

            while (true)
            {
                var key = Console.ReadKey(intercept: true);

                if (key.Key == ConsoleKey.Enter)
                    break;

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password.Length--;
                        Console.Write("\b \b");
                    }
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    password.Append(key.KeyChar);
                    Console.Write("*");
                }
            }

            Console.WriteLine();

            return password.ToString();
        }
    }
}