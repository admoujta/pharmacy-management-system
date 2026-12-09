using System.Data;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.Security;

namespace pharmacy_management_system.Services;

internal sealed class DemoDataSeeder(ApplicationDbContext db, IPasswordHasher<Utilisateur> hasher)
{
    internal const string DatabaseName = "PharmacyNovaDemo";
    internal const string ImportKey = "NOVA-DEMO-V1";
    private const string Migration = "20261209162110_AdvancedOperations";
    private const string Completed = "Import terminé";
    private const string Designated = "Compte désigné";
    private static readonly (string Role, string FirstName, string LastName, string Email, string Description)[] Accounts =
    [
        (RoleNames.Administrateur, "Adam", "Moujtahid", "admin@nova.example", "Administration et contrôle des opérations"),
        (RoleNames.Pharmacien, "Youssef", "Amrani", "pharmacien@nova.example", "Gestion du stock et service au comptoir"),
        (RoleNames.Caissier, "Sara", "Benali", "caissier@nova.example", "Ventes et encaissements")
    ];

    internal static string VerifyTarget(string? connectionString, bool allowIsolatedTest = false)
    {
        var connection = new SqlConnectionStringBuilder(connectionString);
        var name = connection.InitialCatalog;
        const string testPrefix = DatabaseName + "_Test_";
        var test = allowIsolatedTest && name.StartsWith(testPrefix, StringComparison.Ordinal) &&
            Guid.TryParseExact(name[testPrefix.Length..], "N", out _);
        if ((!string.Equals(name, DatabaseName, StringComparison.Ordinal) && !test) ||
            string.IsNullOrEmpty(connection.DataSource) || !string.IsNullOrEmpty(connection.AttachDBFilename))
            throw new InvalidOperationException($"L’import est autorisé uniquement dans la base isolée {DatabaseName}.");
        return name;
    }

    internal async Task<DemoSeedReport> RunAsync(DateTime now, Func<string, string, string> readPassword, bool allowIsolatedTest = false)
    {
        var target = VerifyTarget(db.Database.GetConnectionString(), allowIsolatedTest);
        await db.Database.MigrateAsync();
        if (!(await db.Database.GetAppliedMigrationsAsync()).Contains(Migration))
            throw new InvalidOperationException("La migration AdvancedOperations doit être appliquée avant l’import.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var actual = await db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS [Value]").SingleAsync();
        if (!string.Equals(actual, target, StringComparison.Ordinal))
            throw new InvalidOperationException("La connexion ne cible pas la base de démonstration attendue.");

        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'PharmacieNova.DemoData', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 50002, N'Un import de démonstration est déjà en cours.', 1;
            """);

        var markers = db.JournalAudit.AsNoTracking().Where(entry => entry.Requete == ImportKey);
        if (await markers.AnyAsync(entry => entry.Action == Completed))
        {
            var designated = await (from marker in markers
                                    join user in db.Utilisateurs on marker.EmployeId equals user.IdUtilisateur
                                    where marker.Action == Designated
                                    select new DemoLogin(marker.Cible, user.Email, false)).ToListAsync();
            var totals = await CountRowsAsync();
            await transaction.CommitAsync();
            return new DemoSeedReport(target, false, designated, totals);
        }

        var before = await CountRowsAsync();
        var accounts = await GetAccountsAsync(readPassword);
        var random = new Random(408629);
        var catalog = await DemoCatalog.CreateAsync(db, random, now.Date);
        var actors = accounts.Select(account => new EmployeOperation(account.User.IdUtilisateur,
            $"{account.User.Prenom} {account.User.Nom}")).ToArray();
        var history = new DemoHistory(db, catalog, random, now, actors[0], actors[1], actors[2]);
        await history.ReplayAsync();

        var inventory = new InventoryService(db);
        for (var i = 0; i < accounts.Length; i++)
        {
            var account = accounts[i];
            var employee = actors[i];
            var alerts = await inventory.AlertsAsync(now.Date, 30, 24, employe: employee.Id,
                includeStock: i < 2, includePayments: true);
            var toRead = alerts.Where((alert, index) => !alert.Read && index % 4 == i).Take(5);
            db.NotificationsLues.AddRange(toRead.Select(alert => new NotificationLue
            {
                EmployeId = employee.Id, Cle = alert.Key, Date = now
            }));
            db.JournalAudit.Add(new EntreeAudit
            {
                DateUtc = now.ToUniversalTime(), Action = Designated, Cible = account.Role, Reference = account.User.Email,
                EmployeId = employee.Id, Employe = employee.NomJournal, Requete = ImportKey
            });
        }
        db.JournalAudit.Add(new EntreeAudit
        {
            DateUtc = now.ToUniversalTime(), Action = Completed, Cible = nameof(DemoDataSeeder), Requete = ImportKey,
            Reference = now.ToString("yyyy-MM-dd")
        });
        await db.SaveChangesAsync();
        var after = await CountRowsAsync();
        await transaction.CommitAsync();

        var logins = accounts.Select(account => new DemoLogin(account.Role, account.User.Email, account.Created)).ToArray();
        return new DemoSeedReport(target, true, logins, after.ToDictionary(row => row.Key, row => row.Value - before[row.Key]));
    }

    private async Task<(string Role, Utilisateur User, bool Created)[]> GetAccountsAsync(Func<string, string, string> readPassword)
    {
        var roles = await db.Roles.ToListAsync();
        var users = await db.Utilisateurs.Include(user => user.Role).ToListAsync();
        var accounts = new List<(string, Utilisateur, bool)>();
        foreach (var (roleName, first, last, email, description) in Accounts)
        {
            var matches = users.Where(user => string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length > 1 || matches.Any(user => user.Role.NomRole != roleName || !user.EstActif() ||
                string.IsNullOrEmpty(user.PasswordHash) || string.IsNullOrWhiteSpace(user.SecurityStamp)))
                throw new InvalidOperationException($"Le compte existant {email} ne peut pas être désigné. Vérifiez-le sans écraser ses identifiants.");

            var user = matches.SingleOrDefault();
            if (user is null && roleName == RoleNames.Administrateur)
            {
                var legacy = users.Where(row => string.Equals(row.Email, "qwe@gmail.com", StringComparison.OrdinalIgnoreCase)).ToArray();
                if (legacy.Length == 1 && legacy[0] is { Role.NomRole: RoleNames.Administrateur } && legacy[0].EstActif() &&
                    !string.IsNullOrEmpty(legacy[0].PasswordHash) && !string.IsNullOrWhiteSpace(legacy[0].SecurityStamp))
                    user = legacy[0];
            }
            if (user is not null)
            {
                accounts.Add((roleName, user, false));
                continue;
            }

            var role = roles.FirstOrDefault(row => row.NomRole == roleName);
            if (role is null)
            {
                role = new Role { NomRole = roleName, Description = description };
                roles.Add(role);
                db.Roles.Add(role);
            }
            user = new Utilisateur { Prenom = first, Nom = last, Email = email, Role = role, DoitChangerMotDePasse = true };
            var password = readPassword(roleName, email);
            if (string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > 128)
                throw new InvalidOperationException($"Le mot de passe de {email} doit contenir entre 12 et 128 caractères.");
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Utilisateurs.Add(user);
            accounts.Add((roleName, user, true));
        }
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return accounts.ToArray();
    }

    private async Task<Dictionary<string, long>> CountRowsAsync()
    {
        var rows = await db.Database.SqlQueryRaw<TableCount>("""
            SELECT N'Rôles' AS [Name], COUNT_BIG(*) AS [Total] FROM dbo.Roles
            UNION ALL SELECT N'Utilisateurs', COUNT_BIG(*) FROM dbo.Utilisateurs
            UNION ALL SELECT N'Catégories', COUNT_BIG(*) FROM dbo.Categories
            UNION ALL SELECT N'Médicaments', COUNT_BIG(*) FROM dbo.Medicaments
            UNION ALL SELECT N'Lots', COUNT_BIG(*) FROM dbo.Lots
            UNION ALL SELECT N'Fournisseurs', COUNT_BIG(*) FROM dbo.Fournisseurs
            UNION ALL SELECT N'Clients', COUNT_BIG(*) FROM dbo.Clients
            UNION ALL SELECT N'Approvisionnements', COUNT_BIG(*) FROM dbo.Approvisionnements
            UNION ALL SELECT N'Lignes d’approvisionnement', COUNT_BIG(*) FROM dbo.LignesApprovisionnement
            UNION ALL SELECT N'Ventes', COUNT_BIG(*) FROM dbo.Ventes
            UNION ALL SELECT N'Lignes de vente', COUNT_BIG(*) FROM dbo.LignesVente
            UNION ALL SELECT N'Paiements', COUNT_BIG(*) FROM dbo.Paiements
            UNION ALL SELECT N'Factures', COUNT_BIG(*) FROM dbo.Factures
            UNION ALL SELECT N'Dépenses', COUNT_BIG(*) FROM dbo.Depenses
            UNION ALL SELECT N'Retours', COUNT_BIG(*) FROM dbo.RetoursVente
            UNION ALL SELECT N'Inventaires', COUNT_BIG(*) FROM dbo.SessionsInventaire
            UNION ALL SELECT N'Comptages', COUNT_BIG(*) FROM dbo.ComptagesStock
            UNION ALL SELECT N'Mouvements', COUNT_BIG(*) FROM dbo.MouvementsStock
            UNION ALL SELECT N'Notifications lues', COUNT_BIG(*) FROM dbo.NotificationsLues
            UNION ALL SELECT N'Événements d’audit', COUNT_BIG(*) FROM dbo.JournalAudit
            """).ToListAsync();
        return rows.ToDictionary(row => row.Name, row => row.Total);
    }

    private sealed record TableCount(string Name, long Total);
}

internal sealed record DemoLogin(string Role, string Email, bool Created);

internal sealed record DemoSeedReport(string Database, bool Imported, IReadOnlyList<DemoLogin> Logins,
    IReadOnlyDictionary<string, long> Counts)
{
    internal void WriteTo(TextWriter output)
    {
        output.WriteLine($"Base : {Database}. Migration AdvancedOperations vérifiée.");
        output.WriteLine(Imported ? "Enregistrements ajoutés :" : "Import déjà effectué. Totaux actuels de la base :");
        foreach (var (name, count) in Counts)
            output.WriteLine($"  {name} : {count}");
        foreach (var login in Logins)
            output.WriteLine($"  {login.Role} : {login.Email} ({(login.Created ? "mot de passe temporaire" : "identifiants conservés")})");
        output.WriteLine("Les prix de démonstration en MAD sont illustratifs.");
    }
}

internal static class DemoPasswords
{
    internal static string Read(IConfiguration configuration, string role, string email)
    {
        var key = $"DemoAccounts:{role}:Password";
        var configured = configuration[key];
        if (!string.IsNullOrEmpty(configured))
            return configured;
        if (Console.IsInputRedirected)
            throw new InvalidOperationException($"Renseignez le secret utilisateur {key} ou relancez l’import dans un terminal interactif.");

        Console.Write($"Mot de passe temporaire de {email} : ");
        var password = ReadHidden();
        Console.Write("Confirmez le mot de passe : ");
        if (password != ReadHidden())
            throw new InvalidOperationException("La confirmation du mot de passe ne correspond pas.");
        return password;
    }

    private static string ReadHidden()
    {
        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
                break;
            if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                password.Length--;
            else if (!char.IsControl(key.KeyChar))
                password.Append(key.KeyChar);
        }
        Console.WriteLine();
        return password.ToString();
    }
}
