using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PdfSharp.Fonts;
using PdfSharp.Pdf.IO;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.Services;
using pharmacy_management_system.ViewModels;
using Xunit;

namespace pharmacy_management_system.Tests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("NOVA_SQL_TEST_SERVER")))
            Skip = "Définissez NOVA_SQL_TEST_SERVER pour les tests d’intégration SQL Server.";
    }
}

public sealed class SqlOperationsTests
{
    [SqlServerFact]
    public async Task OperationsKeepStockDocumentsBalancesAndAuditConsistent()
    {
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = Environment.GetEnvironmentVariable("NOVA_SQL_TEST_SERVER"),
            InitialCatalog = "NovaTests_" + Guid.NewGuid().ToString("N"),
            IntegratedSecurity = true, TrustServerCertificate = true, ConnectTimeout = 10
        };
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection.ConnectionString).Options;
        await using var db = new ApplicationDbContext(options);
        try
        {
            await db.GetService<IMigrator>().MigrateAsync("20261207230902_AddUserSecurityFields");
            var role = new Role { NomRole = "Administrateur", Description = "Contrôle automatisé" };
            var user = new Utilisateur { Nom = "Test", Prenom = "Employé", Email = "fixture@example.test", Role = role };
            var customer = new Client { Nom = "Test", Prenom = "Client", Email = "customer@example.test" };
            var category = new Categorie { Libelle = "Catégorie de test", Description = "Contrôle automatisé" };
            var medicine = new Medicament { Nom = "Médicament de test", CodeBarres = "TEST-987", Categorie = category, PrixVente = 42.50m, SeuilAlerte = 4 };
            var early = new Lot { Medicament = medicine, NumeroLot = "LOT-1", DatePeremption = DateTime.Today.AddDays(2), QuantiteStock = 2 };
            var later = new Lot { Medicament = medicine, NumeroLot = "LOT-2", DatePeremption = DateTime.Today.AddDays(8), QuantiteStock = 4 };
            var expired = new Lot { Medicament = medicine, NumeroLot = "LOT-0", DatePeremption = DateTime.Today.AddDays(-1), QuantiteStock = 9 };
            var historical = new Vente
            {
                Client = customer, Utilisateur = user, Statut = "Valide", DateVente = DateTime.Today.AddDays(-2),
                MontantTotal = 42.50m, Lignes = [new LigneVente { Lot = early, Quantite = 1, PrixUnitaire = 42.50m }]
            };
            db.AddRange(historical, later, expired);
            await db.SaveChangesAsync();
            var employee = new EmployeOperation(user.IdUtilisateur, "Employé Test");
            await db.Database.MigrateAsync();
            Assert.Equal(13, await db.Lots.SumAsync(item => item.QuantiteStock) - early.QuantiteStock);
            Assert.True(await db.MouvementsStock.AnyAsync(item => item.Historique && item.Reference == historical.IdVente));
            db.ChangeTracker.Clear();

            var sales = new VenteService(db);
            var inventories = new PhysicalInventoryService(db);
            var inventory = new InventoryService(db);
            var payments = new PaiementService(db);
            var returns = new ReturnsService(db);
            var billing = new BillingDocuments(db);
            var draft = new VenteViewModel
            {
                DateVente = DateTime.Today, IdUtilisateur = employee.Id, IdClient = customer.IdClient,
                Lignes = [new LigneVenteViewModel { IdLot = later.IdLot, Quantite = 3 }]
            };
            var sale = await sales.CreerAsync(draft);
            Assert.Equal(2, await db.LignesVente.CountAsync(line => line.IdVente == sale));
            var stale = await inventories.OuvrirAsync("Contrôle de concurrence", medicine.IdMedicament, employee);
            foreach (var lot in new[] { early, later, expired })
                await inventories.CompterAsync(stale, lot.IdLot, lot.QuantiteStock, employee);
            await sales.ValiderAsync(sale, employee);
            var validation = await Assert.ThrowsAsync<InvalidOperationException>(() => inventories.CloreAsync(stale, true, employee));
            Assert.Contains("a changé", validation.Message);
            db.ChangeTracker.Clear();

            var moves = await db.MouvementsStock.Where(row => row.Reference == sale && !row.Historique).OrderBy(row => row.IdLot).ToListAsync();
            Assert.Equal(new[] { -2, -1 }, moves.Select(row => row.Quantite));
            Assert.All(moves, row => Assert.Equal(employee.Id, row.EmployeId));
            Assert.Equal(9, await db.Lots.Where(lot => lot.IdLot == expired.IdLot).Select(lot => lot.QuantiteStock).SingleAsync());

            var invoice = Assert.IsType<int>(await billing.EmettreAsync(sale, employee));
            Assert.Equal(invoice, await billing.EmettreAsync(sale, employee));
            var doc = await db.Factures.SingleAsync(item => item.Id == invoice);
            var before = doc.Instantane;
            db.Parametres.Add(new ParametresPharmacie { Id = 1, Nom = "Nom modifié pour le test" });
            await db.SaveChangesAsync();
            Assert.Equal(before, (await db.Factures.AsNoTracking().SingleAsync()).Instantane);

            await payments.CreerAsync(new PaiementViewModel { IdVente = sale, Montant = 90.25m, ModePaiement = "Carte" });
            var lineId = await db.LignesVente.Where(line => line.IdVente == sale && line.IdLot == early.IdLot).Select(line => line.IdLigneVente).SingleAsync();
            var returnInput = new ReturnInput { Vente = sale, Ligne = lineId, Quantite = 1, Motif = "Contrôle de quarantaine", Mode = "Carte" };
            var returnId = await returns.EnregistrerAsync(returnInput, employee);
            var returned = await db.RetoursVente.FindAsync(returnId);
            Assert.Equal(5.25m, returned!.Remboursement);
            Assert.Equal(0m, await payments.CalculerResteAPayerAsync(sale));
            Assert.Equal(0, await db.Lots.Where(lot => lot.IdLot == early.IdLot).Select(lot => lot.QuantiteStock).SingleAsync());
            Assert.Equal(0, await db.MouvementsStock.Where(row => row.Type == OperationsLog.Quarantaine).Select(row => row.StockApres).SingleAsync());

            var report = await new FinancialReports(db).ChargerAsync(DateTime.Today, DateTime.Today);
            Assert.Equal(127.50m, report.Total.Chiffre);
            Assert.Equal(90.25m, report.Total.Paiements);
            Assert.Equal(5.25m, report.Total.Remboursements);
            Assert.Equal(42.50m, report.Creances);
            var balance = await db.BalanceAsync(sale, 127.50m);
            var browserAlerts = await inventory.AlertsAsync(DateTime.Today, 30, 20, employe: employee.Id);
            var initialUnread = await inventory.CountAlertsAsync(employee.Id);
            await inventory.LireAsync(employee.Id, 30, browserAlerts[0].Key, true);
            Assert.Equal(initialUnread - 1, await inventory.CountAlertsAsync(employee.Id));
            Assert.Equal(initialUnread, await inventory.CountAlertsAsync(employee.Id + 99));
            await inventory.LireAsync(employee.Id, 30, browserAlerts[0].Key, false);
            Assert.Equal(initialUnread, await inventory.CountAlertsAsync(employee.Id));

            if (OperatingSystem.IsWindows())
            {
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;
                using var pdf = PdfReader.Open(new MemoryStream(NovaPdf.Facture(doc)), PdfDocumentOpenMode.Import);
                Assert.Equal(210, pdf.Pages[0].Width.Millimeter, 0);
                var document = await billing.DocumentAsync(sale);
                using var ticket = PdfReader.Open(new MemoryStream(NovaPdf.Ticket(document!, balance)), PdfDocumentOpenMode.Import);
                Assert.Equal(80, ticket.Pages[0].Width.Millimeter, 0);
                using var finance = PdfReader.Open(new MemoryStream(FinanceExports.Pdf(report)), PdfDocumentOpenMode.Import);
                Assert.Single(finance.Pages);
            }

            var account = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, employee.Id.ToString()), new Claim(ClaimTypes.Name, employee.Nom)], "integration"));
            var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = account } };
            try
            {
                await using var audited = new ApplicationDbContext(options, http);
                audited.Depenses.Add(new Depense { Libelle = "Contrôle", Categorie = "Tests", Montant = 2.55m, Date = DateTime.Today });
                await audited.SaveChangesAsync();
                Assert.True(await audited.JournalAudit.AnyAsync(row => row.EmployeId == employee.Id && row.Cible == nameof(Depense)));
                await Assert.ThrowsAsync<SqlException>(() => audited.Database.ExecuteSqlRawAsync("DELETE FROM dbo.JournalAudit;"));
                var expenses = await new FinancialReports(audited).ChargerAsync(DateTime.Today, DateTime.Today);
                Assert.Equal(2.55m, expenses.Total.Depenses);
            }
            finally { http.HttpContext = null; }
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }
}
