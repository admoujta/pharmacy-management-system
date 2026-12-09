using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.Security;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;
using Xunit;

namespace pharmacy_management_system.Tests;

public sealed class DemoDataSeederTests
{
    [Theory]
    [InlineData("Server=.\\SQLEXPRESS;Database=PharmacyDB")]
    [InlineData("Server=.\\SQLEXPRESS")]
    [InlineData("Server=.\\SQLEXPRESS;Database=PharmacyNovaDemo_Copy")]
    [InlineData("Server=.\\SQLEXPRESS;Database=PharmacyNovaDemo;AttachDbFilename=C:\\PharmacyDB.mdf")]
    public void RefusesUnapprovedDatabase(string connection) =>
        Assert.Throws<InvalidOperationException>(() => DemoDataSeeder.VerifyTarget(connection));

    [SqlServerFact]
    public async Task SeedsIsolatedHistoryTwiceAndReconcilesEveryOperation()
    {
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = Environment.GetEnvironmentVariable("NOVA_SQL_TEST_SERVER"),
            InitialCatalog = "PharmacyNovaDemo_Test_" + Guid.NewGuid().ToString("N"),
            IntegratedSecurity = true, TrustServerCertificate = true, ConnectTimeout = 10
        };
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection.ConnectionString).Options;
        await using var db = new ApplicationDbContext(options);
        var hasher = new PasswordHasher<Utilisateur>();
        var legacyPassword = Guid.NewGuid().ToString("N");
        var legacy = new Utilisateur
        {
            Email = "qwe@gmail.com", Nom = "Moujtahid", Prenom = "Adam",
            Role = new Role { NomRole = RoleNames.Administrateur, Description = "Compte existant" }
        };
        legacy.PasswordHash = hasher.HashPassword(legacy, legacyPassword);
        var priorStamp = legacy.SecurityStamp;
        var priorHash = legacy.PasswordHash;
        var passwords = new Dictionary<string, string> { [legacy.Email] = legacyPassword };
        var now = DateTime.Today.AddHours(12);

        try
        {
            await db.Database.MigrateAsync();
            db.Utilisateurs.Add(legacy);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var first = await new DemoDataSeeder(db, hasher).RunAsync(now, (_, email) =>
            {
                var password = Guid.NewGuid().ToString("N");
                passwords.Add(email, password);
                return password;
            }, allowIsolatedTest: true);
            Assert.True(first.Imported);
            Assert.Equal(2, first.Counts["Utilisateurs"]);
            Assert.Equal(2, first.Counts["Rôles"]);
            Assert.Equal(15, first.Counts["Catégories"]);
            Assert.Equal(150, first.Counts["Médicaments"]);
            Assert.Equal(300, first.Counts["Lots"]);
            Assert.Equal(20, first.Counts["Fournisseurs"]);
            Assert.Equal(200, first.Counts["Clients"]);
            Assert.Equal(100, first.Counts["Approvisionnements"]);
            Assert.Equal(500, first.Counts["Lignes d’approvisionnement"]);
            Assert.Equal(1500, first.Counts["Ventes"]);
            Assert.InRange(first.Counts["Lignes de vente"], 4500, 4550);
            Assert.Equal(1800, first.Counts["Paiements"]);
            Assert.Equal(1000, first.Counts["Factures"]);
            Assert.Equal(80, first.Counts["Dépenses"]);
            Assert.Equal(30, first.Counts["Retours"]);
            Assert.Equal(10, first.Counts["Inventaires"]);

            await using var rerunContext = new ApplicationDbContext(options);
            var second = await new DemoDataSeeder(rerunContext, hasher).RunAsync(now, (_, _) =>
                throw new InvalidOperationException("Un second import ne doit pas demander de mot de passe."), allowIsolatedTest: true);
            Assert.False(second.Imported);
            Assert.Equal(3, second.Counts["Utilisateurs"]);
            Assert.Equal(3, second.Counts["Rôles"]);
            foreach (var (name, count) in first.Counts.Where(pair => pair.Key is not ("Utilisateurs" or "Rôles")))
                Assert.Equal(count, second.Counts[name]);

            var auth = new AuthService(db, hasher);
            var inventory = new InventoryService(db);
            foreach (var login in first.Logins)
            {
                var user = await auth.AuthentifierAsync(login.Email, passwords[login.Email]);
                Assert.NotNull(user);
                Assert.True(auth.CreerIdentite(user).IsInRole(login.Role));
                Assert.Equal(login.Created, user.DoitChangerMotDePasse);
                if (!login.Created)
                {
                    Assert.Equal(priorStamp, user.SecurityStamp);
                    Assert.Equal(priorHash, user.PasswordHash);
                }
                var stock = login.Role != RoleNames.Caissier;
                Assert.NotEmpty(await inventory.AlertsAsync(now.Date, 30, 24, employe: user.IdUtilisateur, filter: "lu",
                    includeStock: stock, includePayments: true));
                var unread = await inventory.AlertsAsync(now.Date, 30, 1000, employe: user.IdUtilisateur, filter: "non-lu",
                    includeStock: stock, includePayments: true);
                Assert.Contains(unread, alert => alert.Controller == "Ventes");
                if (!stock)
                    Assert.All(unread, alert => Assert.Equal("Ventes", alert.Controller));
            }

            var lots = await db.Lots.AsNoTracking().ToDictionaryAsync(lot => lot.IdLot);
            await VerifyStockAsync(db, lots);
            await VerifyFinancesAsync(db, lots, now);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static async Task VerifyStockAsync(ApplicationDbContext db, Dictionary<int, Lot> lots)
    {
        var orders = await db.Approvisionnements.AsNoTracking().Include(order => order.Lignes).ToDictionaryAsync(order => order.IdApprovisionnement);
        var sales = await db.Ventes.AsNoTracking().Include(sale => sale.Lignes).ToDictionaryAsync(sale => sale.IdVente);
        var returns = await db.RetoursVente.AsNoTracking().ToDictionaryAsync(item => item.Id);
        var counts = await db.SessionsInventaire.AsNoTracking().Include(row => row.Comptages).ToDictionaryAsync(row => row.Id);
        var ledger = await db.MouvementsStock.AsNoTracking().OrderBy(move => move.Date).ThenBy(move => move.Id).ToListAsync();
        var balances = lots.Keys.ToDictionary(id => id, _ => 0);
        var batches = lots.Values.ToLookup(lot => lot.IdMedicament);
        foreach (var move in ledger)
        {
            var lot = lots[move.IdLot];
            switch (move.Type)
            {
                case OperationsLog.Approvisionnement:
                    var order = orders[move.Reference];
                    Assert.Equal("Valide", order.Statut);
                    Assert.Equal(order.DateApprovisionnement, move.Date);
                    Assert.True(lot.DatePeremption >= move.Date.Date);
                    Assert.Equal(order.Lignes.Single(line => line.IdLot == lot.IdLot).Quantite, move.Quantite);
                    break;
                case OperationsLog.Vente:
                    var sale = sales[move.Reference];
                    Assert.Equal("Valide", sale.Statut);
                    Assert.Equal(sale.DateVente, move.Date);
                    Assert.Equal(sale.Lignes.Single(line => line.IdLot == lot.IdLot).Quantite, -move.Quantite);
                    var selected = batches[lot.IdMedicament].Where(batch => batch.DatePeremption >= move.Date.Date && balances[batch.IdLot] > 0)
                        .OrderBy(batch => batch.DatePeremption).ThenBy(batch => batch.IdLot).First();
                    Assert.Equal(lot.IdLot, selected.IdLot);
                    break;
                case OperationsLog.Inventaire:
                    var count = counts[move.Reference];
                    var row = count.Comptages.Single(item => item.IdLot == lot.IdLot);
                    Assert.Equal("Validé", count.Statut);
                    Assert.Equal(balances[lot.IdLot], row.Attendu);
                    Assert.Equal(row.Compte - row.Attendu, move.Quantite);
                    break;
                case OperationsLog.Quarantaine:
                    Assert.Equal(returns[move.Reference].Quantite, move.Quantite);
                    Assert.Equal(returns[move.Reference].IdLot, move.IdLot);
                    break;
                default:
                    Assert.Fail($"Mouvement inconnu : {move.Type}");
                    break;
            }
            if (move.Type != OperationsLog.Quarantaine)
                balances[lot.IdLot] += move.Quantite;
            Assert.Equal(balances[lot.IdLot], move.StockApres);
            Assert.True(balances[lot.IdLot] >= 0);
        }
        Assert.Equal(orders.Values.Where(order => order.Statut == "Valide").Sum(order => order.Lignes.Count),
            ledger.Count(move => move.Type == OperationsLog.Approvisionnement));
        Assert.Equal(sales.Values.Where(sale => sale.Statut == "Valide").Sum(sale => sale.Lignes.Count),
            ledger.Count(move => move.Type == OperationsLog.Vente));
        Assert.Equal(returns.Count, ledger.Count(move => move.Type == OperationsLog.Quarantaine));
        Assert.All(lots.Values, lot => Assert.Equal(balances[lot.IdLot], lot.QuantiteStock));
        Assert.All(ledger.GroupBy(move => (move.Type, move.Reference, move.IdLot)), group => Assert.Single(group));
    }

    private static async Task VerifyFinancesAsync(ApplicationDbContext db, Dictionary<int, Lot> lots, DateTime now)
    {
        var sales = await db.Ventes.AsNoTracking().Include(sale => sale.Lignes).ToListAsync();
        var paid = await db.Paiements.AsNoTracking().ToListAsync();
        var returned = await db.RetoursVente.AsNoTracking().ToListAsync();
        var invoices = await db.Factures.AsNoTracking().ToDictionaryAsync(invoice => invoice.IdVente);
        var payments = paid.ToLookup(row => row.IdVente);
        var returns = returned.ToLookup(row => row.IdVente);
        var valid = sales.Where(sale => sale.Statut == "Valide").ToArray();
        decimal outstanding = 0;
        foreach (var sale in sales)
        {
            Assert.InRange(sale.DateVente, now.Date.AddMonths(-6), now);
            Assert.Equal(sale.CalculerTotal(), sale.MontantTotal);
            if (sale.Statut != "Valide")
            {
                Assert.Empty(payments[sale.IdVente]);
                Assert.Empty(returns[sale.IdVente]);
                Assert.False(invoices.ContainsKey(sale.IdVente));
                continue;
            }
            var grossPaid = payments[sale.IdVente].Sum(payment => payment.Montant);
            foreach (var payment in payments[sale.IdVente])
            {
                Assert.InRange(payment.DatePaiement, sale.DateVente, now);
                Assert.Contains(payment.ModePaiement, PaiementService.ModesAutorises);
                Assert.True(payment.Montant > 0);
            }
            Assert.InRange(grossPaid, 0, sale.MontantTotal);
            var balance = new SaleBalance(sale.MontantTotal, grossPaid, 0, 0);
            foreach (var returnedItem in returns[sale.IdVente])
            {
                var line = sale.Lignes.Single(item => item.IdLigneVente == returnedItem.IdLigneVente);
                Assert.InRange(returnedItem.Date, sale.DateVente, now);
                Assert.Equal(line.IdLot, returnedItem.IdLot);
                Assert.InRange(returnedItem.Quantite, 1, line.Quantite);
                Assert.Equal(line.PrixUnitaire * returnedItem.Quantite, returnedItem.Avoir);
                Assert.Equal(balance.Rembourser(returnedItem.Avoir), returnedItem.Remboursement);
                balance = balance with { Avoirs = balance.Avoirs + returnedItem.Avoir, Remboursements = balance.Remboursements + returnedItem.Remboursement };
            }
            Assert.True(balance.Reste >= 0);
            Assert.True(balance.Encaisse >= 0);
            outstanding += balance.Reste;
            if (invoices.TryGetValue(sale.IdVente, out var invoice))
            {
                var snapshot = JsonSerializer.Deserialize<SaleDocument>(invoice.Instantane);
                Assert.NotNull(snapshot);
                Assert.Equal(sale.IdVente, snapshot.SaleId);
                Assert.Equal(sale.MontantTotal, invoice.Montant);
                Assert.Equal(invoice.Montant, snapshot.Lines.Sum(line => line.Price * line.Quantity));
                Assert.Equal(grossPaid, snapshot.PaymentAtIssue?.Paiements);
                Assert.Equal(0, snapshot.PaymentAtIssue?.Avoirs);
                Assert.InRange(invoice.Emission, sale.DateVente, now);
            }
        }

        var today = now.Date;
        var medicines = await db.Medicaments.AsNoTracking().Include(medicine => medicine.Categorie)
            .ToDictionaryAsync(medicine => medicine.IdMedicament);
        var units = lots.Values.Where(lot => lot.DatePeremption >= today)
            .ToLookup(lot => lot.IdMedicament);
        var stock = medicines.Values.Select(medicine => (medicine.SeuilAlerte,
            Quantity: units[medicine.IdMedicament].Sum(lot => lot.QuantiteStock))).ToArray();
        var expiry = lots.Values.Where(lot => lot.QuantiteStock > 0).Select(lot => (lot.DatePeremption - today).Days).ToArray();
        var recentOrders = await db.Approvisionnements.OrderByDescending(order => order.DateApprovisionnement)
            .ThenByDescending(order => order.IdApprovisionnement).Take(5).Select(order => order.IdApprovisionnement).ToListAsync();
        var dashboard = new DashboardService(db, new InventoryService(db));
        var week = today.AddDays(-((int)today.DayOfWeek + 6) % 7);
        var month = new DateTime(today.Year, today.Month, 1);
        var periods = new[] { DashboardPeriod.Resolve("personnalise", today.AddMonths(-6), today.AddMonths(-1), today),
            DashboardPeriod.Resolve("personnalise", today.AddDays(-1), today.AddDays(-1), today) }
            .Concat(new[] { "1", "7", "14", "30" }.Select(key => DashboardPeriod.Resolve(key, null, null, today)));
        foreach (var period in periods)
        {
            var chart = await dashboard.LoadAsync(period, today, true);
            var selected = valid.Where(sale => sale.DateVente.Date >= period.Start && sale.DateVente.Date <= period.End).ToArray();
            var total = selected.Sum(sale => sale.MontantTotal);
            Assert.True(total > 0);
            Assert.Equal(valid.Where(sale => sale.DateVente.Date == today).Sum(sale => sale.MontantTotal), chart.VentesJour);
            Assert.Equal(valid.Count(sale => sale.DateVente.Date == today), chart.NombreVentesJour);
            Assert.Equal(valid.Where(sale => sale.DateVente.Date >= week).Sum(sale => sale.MontantTotal), chart.VentesSemaine);
            Assert.Equal(valid.Where(sale => sale.DateVente.Date >= month).Sum(sale => sale.MontantTotal), chart.VentesMois);
            Assert.Equal(total, chart.VentesParJour.Sum(day => day.Montant));
            Assert.Equal(selected.Length, chart.VentesParJour.Sum(day => day.Ventes));
            var categoryTotals = selected.SelectMany(sale => sale.Lignes)
                .GroupBy(line => medicines[lots[line.IdLot].IdMedicament].Categorie.Libelle)
                .ToDictionary(group => group.Key, group => group.Sum(line => line.CalculerSousTotal()));
            Assert.Equal(categoryTotals.Count, chart.RevenusParCategorie.Count);
            Assert.All(chart.RevenusParCategorie, item => Assert.Equal(categoryTotals[item.Libelle], item.Valeur));
            var periodPayments = paid.Where(payment => payment.DatePaiement.Date >= period.Start && payment.DatePaiement.Date <= period.End)
                .GroupBy(payment => payment.ModePaiement == "Especes" ? "Espèces" : payment.ModePaiement)
                .ToDictionary(group => group.Key, group => group.Sum(payment => payment.Montant));
            Assert.Equal(periodPayments.Values.Sum(), chart.PaiementsCollectes);
            Assert.Equal(periodPayments.Count, chart.ModesPaiement.Count);
            Assert.All(chart.ModesPaiement, item => Assert.Equal(periodPayments[item.Libelle], item.Valeur));
            var bestselling = selected.SelectMany(sale => sale.Lignes).GroupBy(line => lots[line.IdLot].IdMedicament)
                .Select(group => (decimal)group.Sum(line => line.Quantite)).OrderByDescending(units => units).Take(8);
            Assert.Equal(bestselling, chart.MeilleuresVentes.Select(item => item.Valeur));
            Assert.Equal(150, chart.NombreMedicaments);
            Assert.Equal(200, chart.NombreClients);
            Assert.Equal(stock.Sum(item => item.Quantity), chart.StockDisponible);
            Assert.Equal(outstanding, chart.ResteARecevoir);
            Assert.Equal(stock.Count(item => item.Quantity == 0), chart.Ruptures);
            Assert.Equal(stock.Count(item => item.Quantity > 0 && item.Quantity <= item.SeuilAlerte), chart.StockFaible);
            Assert.Equal(expiry.Count(days => days < 0), chart.LotsPerimes);
            Assert.Equal(expiry.Count(days => days is >= 0 and <= 30), chart.Expirations30);
            Assert.Equal(expiry.Count(days => days is > 30 and <= 60), chart.Expirations60);
            Assert.Equal(expiry.Count(days => days is > 60 and <= 90), chart.Expirations90);
            Assert.True(chart.Ruptures > 0 && chart.StockFaible > 0 && chart.LotsPerimes > 0 && chart.Expirations30 > 0 &&
                chart.Expirations60 > 0 && chart.Expirations90 > 0);
            Assert.Equal(valid.OrderByDescending(sale => sale.DateVente).Take(5).Select(sale => sale.IdVente), chart.VentesRecentes.Select(row => row.Id));
            Assert.Equal(recentOrders, chart.ApprovisionnementsRecents.Select(row => row.Id));
        }
        var report = await new FinancialReports(db).ChargerAsync(today.AddMonths(-6), today);
        Assert.Equal(valid.Sum(sale => sale.MontantTotal), report.Total.Chiffre);
        Assert.Equal(paid.Sum(payment => payment.Montant), report.Total.Paiements);
        Assert.Equal(returned.Sum(row => row.Avoir), report.Total.Avoirs);
        Assert.Equal(returned.Sum(row => row.Remboursement), report.Total.Remboursements);
        Assert.Equal(outstanding, report.Creances);
        Assert.Equal(await db.Depenses.SumAsync(expense => expense.Montant), report.Total.Depenses);
    }
}
