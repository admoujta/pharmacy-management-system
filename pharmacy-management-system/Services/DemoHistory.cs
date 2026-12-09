using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services;

internal sealed class DemoHistory(ApplicationDbContext db, DemoCatalog catalog, Random random, DateTime now,
    EmployeOperation admin, EmployeOperation pharmacist, EmployeOperation cashier)
{
    private const int ValidatedSales = 1485;
    private readonly DateTime firstDay = now.Date.AddMonths(-6);
    private readonly Dictionary<int, Lot> lotsById = catalog.Lots.ToDictionary(lot => lot.IdLot);
    private readonly List<StockOperation> stock = [];
    private readonly List<Approvisionnement> orders = [];
    private readonly List<HistoricalSale> sales = [];
    private readonly List<HistoricalCount> counts = [];
    private readonly List<EntreeAudit> audit = [];

    internal async Task ReplayAsync()
    {
        CreateOrders();
        var days = (now.Date - firstDay).Days + 1;
        var dates = Enumerable.Range(0, days).Select(i => firstDay.AddDays(i)).ToArray();
        var totalWeight = dates.Sum(SalesWeight);
        var cumulativeWeight = 0;
        var inventoryNumber = 0;
        var deliveries = orders.Where(order => order.Statut == "Valide").ToLookup(order => order.DateApprovisionnement.Date);

        for (var dayIndex = 0; dayIndex < days; dayIndex++)
        {
            var day = dates[dayIndex];
            var end = day == now.Date ? now : day.AddHours(20);
            foreach (var order in deliveries[day])
                Receive(order);

            cumulativeWeight += SalesWeight(day);
            var target = ValidatedSales * cumulativeWeight / totalWeight;
            var salesToday = target - sales.Count + (day == now.Date ? 15 : 0);
            var slot = (end - day) / (salesToday * 4 + 5);
            for (var i = 0; i < salesToday; i++)
                CreateSale(day + slot * (i * 4 + 1), slot);

            if (inventoryNumber < 8 && dayIndex == (inventoryNumber + 1) * (days - 1) / 9)
                CountInventory(inventoryNumber++, end);
        }

        CountInventory(inventoryNumber++, now);
        CountInventory(inventoryNumber, now);
        await PersistAsync();
    }

    private static int SalesWeight(DateTime day) => day.DayOfWeek switch
    {
        DayOfWeek.Saturday => 11,
        DayOfWeek.Sunday => 6,
        DayOfWeek.Friday => 9,
        _ => 8
    };

    private void CreateOrders()
    {
        var days = (now.Date - firstDay).Days;
        var replenishable = catalog.Lots.Where((lot, index) => index % 2 == 1 &&
            !DemoCatalog.IsLowStock(index / 2) && !DemoCatalog.IsOutOfStock(index / 2)).ToArray();
        for (var i = 0; i < 100; i++)
        {
            var opening = i < 60;
            var date = opening ? firstDay : firstDay.AddDays(1 + (i - 60) * (days - 2) / 39);
            var order = new Approvisionnement
            {
                DateApprovisionnement = date.AddSeconds(opening ? i : 0),
                IdFournisseur = catalog.Suppliers[i % catalog.Suppliers.Length].IdFournisseur,
                IdUtilisateur = pharmacist.Id
            };
            var selected = opening ? catalog.Lots.Skip(i * 5).Take(5) :
                replenishable.Skip((i - 60) * 5 % (replenishable.Length - 4)).Take(5);
            foreach (var lot in selected)
            {
                var index = Array.IndexOf(catalog.Medicines, lot.Medicament);
                var quantity = DemoCatalog.IsLowStock(index) ? random.Next(2, 6) :
                    opening ? random.Next(85, 141) : random.Next(20, 61);
                order.Lignes.Add(new LigneApprovisionnement
                {
                    IdLot = lot.IdLot, Quantite = quantity,
                    PrixAchat = decimal.Round(lot.Medicament.PrixVente * random.Next(58, 80) / 100, 2)
                });
            }
            if (i < 96)
                order.Valider();
            orders.Add(order);
        }
    }

    private void Receive(Approvisionnement order)
    {
        foreach (var line in order.Lignes)
        {
            var lot = lotsById[line.IdLot];
            if (lot.DatePeremption.Date < order.DateApprovisionnement.Date || line.Quantite <= 0 || line.PrixAchat <= 0)
                throw new InvalidOperationException("Réception historique invalide.");
            Move(lot, OperationsLog.Approvisionnement, () => order.IdApprovisionnement,
                line.Quantite, order.DateApprovisionnement, pharmacist);
        }
    }

    private void CreateSale(DateTime date, TimeSpan slot)
    {
        var index = sales.Count;
        var employee = index % 7 == 0 ? pharmacist : index % 23 == 0 ? admin : cashier;
        var customer = index % 5 == 0 ? null : catalog.Customers[random.Next(catalog.Customers.Length)];
        var sale = new Vente { DateVente = date, IdClient = customer?.IdClient, IdUtilisateur = employee.Id };
        var valid = index < ValidatedSales;
        var basket = new HashSet<int>();
        while (basket.Count < 3)
        {
            var medicine = random.Next(random.Next(4) == 0 ? 35 : catalog.Medicines.Length);
            if (DemoCatalog.IsLowStock(medicine) || DemoCatalog.IsOutOfStock(medicine) || !basket.Add(medicine))
                continue;

            var lots = catalog.Lots.AsSpan(medicine * 2, 2).ToArray();
            var quantity = random.Next(1, 4);
            foreach (var (lot, units) in FefoAllocator.Allouer(lots, quantity, date))
            {
                sale.Lignes.Add(new LigneVente { IdLot = lot.IdLot, Quantite = units, PrixUnitaire = lot.Medicament.PrixVente });
                if (valid)
                    Move(lot, OperationsLog.Vente, () => sale.IdVente, -units, date, employee);
            }
        }
        sale.MontantTotal = sale.CalculerTotal();
        if (valid)
            sale.Valider();

        // This permutation spreads different payment scenarios over the full date range.
        var rank = index * 619 % ValidatedSales;
        var payments = valid ? CreatePayments(sale, rank, date + slot, slot) : [];
        sales.Add(new HistoricalSale(sale, customer, employee, payments, valid && rank < 1000 ? date + slot * 3 : null));
    }

    private Paiement[] CreatePayments(Vente sale, int rank, DateTime date, TimeSpan slot)
    {
        if (rank < 90)
            return [];
        var balance = new SaleBalance(sale.MontantTotal, 0, 0, 0);
        var partial = rank is < 200 or (>= 495 and < 675);
        var paid = partial ? decimal.Round(balance.Reste * random.Next(30, 76) / 100, 2) : balance.Reste;
        var mode = PaiementService.ModesAutorises[random.Next(10) switch { < 5 => 0, < 9 => 1, _ => 2 }];
        if (rank >= 495)
            return [new Paiement { Montant = paid, DatePaiement = date, ModePaiement = mode }];
        var first = decimal.Round(paid * random.Next(35, 66) / 100, 2);
        return
        [
            new Paiement { Montant = first, DatePaiement = date, ModePaiement = mode },
            new Paiement { Montant = paid - first, DatePaiement = date + slot, ModePaiement = PaiementService.ModesAutorises[random.Next(3)] }
        ];
    }

    private void CountInventory(int number, DateTime date)
    {
        string[] labels = ["Comptage des antalgiques", "Contrôle du rayon dermatologie", "Contrôle des compléments",
            "Contrôle des antihistaminiques", "Comptage des dispositifs médicaux", "Contrôle du rayon pédiatrie",
            "Comptage de la gamme digestive", "Recomptage du rayon hygiène", "Comptage ophtalmologie", "Comptage parapharmacie"];
        int[] scope = [0, 41, 32, 72, 144, 111, 63, 127, 103, 134];
        var closed = number < 8;
        var apply = number < 7;
        var session = new SessionInventaire
        {
            Libelle = labels[number], Ouverture = date, Cloture = closed ? date : null,
            Statut = apply ? "Validé" : closed ? "Annulé" : "Ouvert", AuteurId = pharmacist.Id, Auteur = pharmacist.NomJournal,
            ValidateurId = closed ? admin.Id : null, Validateur = closed ? admin.NomJournal : null
        };
        var rows = new List<ComptageStock>();
        foreach (var lot in catalog.Lots.Skip(scope[number] * 2).Take(2))
        {
            var counted = number < 9 || rows.Count == 0;
            var delta = rows.Count == 0 && lot.DatePeremption.Date >= date.Date && lot.QuantiteStock > 0
                ? -1 : rows.Count == 1 && number % 3 == 2 ? 1 : 0;
            rows.Add(new ComptageStock
            {
                IdLot = lot.IdLot, Lot = lot.NumeroLot, Produit = lot.Medicament.Nom, Attendu = lot.QuantiteStock,
                Compte = counted ? lot.QuantiteStock + delta : null,
                CompteurId = counted ? pharmacist.Id : null, Compteur = counted ? pharmacist.NomJournal : null
            });
            if (apply && delta != 0)
                Move(lot, OperationsLog.Inventaire, () => session.Id, delta, date, admin);
        }
        counts.Add(new HistoricalCount(session, rows));
    }

    private void Move(Lot lot, string type, Func<int> reference, int delta, DateTime date, EmployeOperation employee)
    {
        lot.QuantiteStock = checked(lot.QuantiteStock + delta);
        if (lot.QuantiteStock < 0)
            throw new InvalidOperationException($"Stock historique négatif pour {lot.NumeroLot}.");
        stock.Add(new StockOperation(lot, type, reference, delta, date, employee));
    }

    private async Task PersistAsync()
    {
        db.Approvisionnements.AddRange(orders);
        db.Ventes.AddRange(sales.Select(row => row.Sale));
        db.SessionsInventaire.AddRange(counts.Select(row => row.Session));
        await SaveBatchAsync();

        var invoices = new List<Facture>();
        foreach (var row in sales)
        {
            var sale = row.Sale;
            sale.Client = row.Customer;
            foreach (var line in sale.Lignes)
                line.Lot = lotsById[line.IdLot];
            foreach (var payment in row.Payments)
                payment.IdVente = sale.IdVente;
            if (row.InvoiceDate is { } date)
            {
                var balance = new SaleBalance(sale.MontantTotal, row.Payments.Sum(payment => payment.Montant), 0, 0);
                invoices.Add(BillingDocuments.Issue(BillingDocuments.Snapshot(sale, catalog.Pharmacy), balance, row.Employee, date));
            }
        }

        var expenses = CreateExpenses();
        var returns = CreateReturns();
        db.Paiements.AddRange(sales.SelectMany(row => row.Payments));
        db.Factures.AddRange(invoices);
        db.Depenses.AddRange(expenses);
        db.RetoursVente.AddRange(returns);
        await SaveBatchAsync();

        foreach (var item in returns)
            stock.Add(new StockOperation(lotsById[item.IdLot], OperationsLog.Quarantaine, () => item.Id,
                item.Quantite, item.Date, pharmacist));
        await PersistStockAsync();
        AddAudit(invoices, expenses, returns);
        db.JournalAudit.AddRange(audit.OrderBy(entry => entry.DateUtc));
        await SaveBatchAsync();
    }

    private List<RetourVente> CreateReturns()
    {
        var eligible = sales.Where(row => row.Sale.Statut == "Valide" && row.Sale.DateVente < now.Date.AddDays(-7)).ToArray();
        var selected = eligible.Where(row => row.Payments.Length == 0).Where((_, i) => i % 10 == 1).Take(8)
            .Concat(eligible.Where(row => row.Payments.Sum(payment => payment.Montant) == row.Sale.MontantTotal)
                .Where((_, i) => i % 35 == 3).Take(12))
            .Concat(eligible.Where(row => row.Payments.Length > 0 && row.Payments.Sum(payment => payment.Montant) < row.Sale.MontantTotal)
                .Where((_, i) => i % 20 == 2).Take(10));
        return selected.Select((row, i) =>
        {
            var line = row.Sale.Lignes.OrderByDescending(line => line.PrixUnitaire).First();
            var quantity = i % 4 == 0 ? line.Quantite : 1;
            var balance = new SaleBalance(row.Sale.MontantTotal, row.Payments.Sum(payment => payment.Montant), 0, 0);
            var credit = line.PrixUnitaire * quantity;
            var refund = balance.Rembourser(credit);
            return new RetourVente
            {
                IdVente = row.Sale.IdVente, IdLigneVente = line.IdLigneVente, IdLot = line.IdLot,
                Produit = line.Lot.Medicament.Nom, Lot = line.Lot.NumeroLot, Quantite = quantity,
                Avoir = credit, Remboursement = refund, Mode = refund > 0 ? row.Payments[0].ModePaiement : null,
                Motif = i % 2 == 0 ? "Erreur de référence signalée au comptoir" : "Emballage endommagé signalé après la vente",
                Date = row.Sale.DateVente.Date.AddDays(1 + i % 6).AddHours(13),
                EmployeId = pharmacist.Id, Employe = pharmacist.NomJournal
            };
        }).OrderBy(item => item.Date).ToList();
    }

    private List<Depense> CreateExpenses()
    {
        (string Category, string Label, int Amount)[] entries =
        [
            ("Loyer", "Loyer mensuel du local", 4500), ("Électricité", "Provision de consommation électrique", 680),
            ("Internet", "Abonnement internet professionnel", 299), ("Transport", "Transport des commandes", 220),
            ("Maintenance", "Entretien des équipements", 480), ("Fournitures", "Fournitures de bureau et rouleaux de caisse", 175),
            ("Entretien", "Produits de nettoyage et consommables", 125)
        ];
        var expenses = new List<Depense>();
        var days = (now.Date - firstDay).Days;
        for (var i = 0; i < 80; i++)
        {
            var entry = i % 13 == 0 ? entries[0] : entries[1 + i % (entries.Length - 1)];
            expenses.Add(new Depense
            {
                Date = firstDay.AddDays(i * days / 79), Categorie = entry.Category, Libelle = entry.Label,
                Montant = entry.Category == "Loyer" ? entry.Amount : entry.Amount + random.Next(0, 75) / 2m,
                EmployeId = admin.Id, Employe = admin.NomJournal
            });
        }
        return expenses;
    }

    private async Task PersistStockAsync()
    {
        var current = new Dictionary<int, int>();
        var movements = new List<MouvementStock>();
        foreach (var operation in stock.OrderBy(item => item.Date))
        {
            var id = operation.Lot.IdLot;
            var after = current.GetValueOrDefault(id);
            if (operation.Type != OperationsLog.Quarantaine)
                after += operation.Delta;
            if (after < 0)
                throw new InvalidOperationException("Le journal reconstitué contient un stock négatif.");
            current[id] = after;
            movements.Add(new MouvementStock
            {
                IdLot = id, Produit = operation.Lot.Medicament.Nom, Lot = operation.Lot.NumeroLot, Type = operation.Type,
                Reference = operation.Reference(), Quantite = operation.Delta, StockApres = after, Date = operation.Date,
                EmployeId = operation.Employee.Id, Employe = operation.Employee.NomJournal
            });
        }
        foreach (var lot in catalog.Lots)
        {
            if (current.GetValueOrDefault(lot.IdLot) != lot.QuantiteStock)
                throw new InvalidOperationException($"Le journal et le stock du lot {lot.NumeroLot} divergent.");
            db.Entry(lot).Property(row => row.QuantiteStock).IsModified = true;
        }
        db.MouvementsStock.AddRange(movements);
        await SaveBatchAsync();

        var byLot = movements.ToLookup(move => move.IdLot);
        foreach (var count in counts)
        foreach (var row in count.Rows)
        {
            row.SessionInventaireId = count.Session.Id;
            row.DernierMouvement = byLot[row.IdLot].Where(move => move.Date < count.Session.Ouverture).Max(move => (long?)move.Id) ?? 0;
            db.ComptagesStock.Add(row);
        }
        await SaveBatchAsync();
    }

    private void AddAudit(IEnumerable<Facture> invoices, IEnumerable<Depense> expenses, IEnumerable<RetourVente> returns)
    {
        foreach (var order in orders)
        {
            Log(order.DateApprovisionnement, pharmacist, "Création", nameof(Approvisionnement), order.IdApprovisionnement);
            if (order.Statut == "Valide")
                Log(order.DateApprovisionnement, pharmacist, "Validation", nameof(Approvisionnement), order.IdApprovisionnement);
        }
        foreach (var row in sales)
        {
            Log(row.Sale.DateVente, row.Employee, "Création", nameof(Vente), row.Sale.IdVente);
            if (row.Sale.Statut == "Valide")
                Log(row.Sale.DateVente, row.Employee, "Validation", nameof(Vente), row.Sale.IdVente);
            foreach (var payment in row.Payments)
                Log(payment.DatePaiement, row.Employee, "Encaissement", nameof(Paiement), payment.IdPaiement);
        }
        foreach (var invoice in invoices)
            Log(invoice.Emission, salesByEmployee(invoice.EmployeId), "Émission", nameof(Facture), invoice.Id);
        foreach (var expense in expenses)
            Log(expense.Date, admin, "Création", nameof(Depense), expense.Id);
        foreach (var item in returns)
            Log(item.Date, pharmacist, "Mise en quarantaine", nameof(RetourVente), item.Id);
        foreach (var count in counts)
        {
            var session = count.Session;
            Log(session.Ouverture, pharmacist, "Ouverture", nameof(SessionInventaire), session.Id);
            if (count.Rows.Any(row => row.Compte.HasValue))
                Log(session.Ouverture, pharmacist, "Comptage", nameof(SessionInventaire), session.Id);
            if (session.Cloture is { } date)
                Log(date, admin, session.Statut == "Validé" ? "Validation" : "Annulation", nameof(SessionInventaire), session.Id);
        }

        EmployeOperation salesByEmployee(int id) => id == pharmacist.Id ? pharmacist : id == admin.Id ? admin : cashier;
    }

    private void Log(DateTime date, EmployeOperation employee, string action, string target, int id) =>
        audit.Add(new EntreeAudit
        {
            DateUtc = date.ToUniversalTime(), EmployeId = employee.Id, Employe = employee.NomJournal,
            Action = action, Cible = target, Reference = id.ToString(), Requete = DemoDataSeeder.ImportKey
        });

    private async Task SaveBatchAsync()
    {
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    private sealed record HistoricalSale(Vente Sale, Client? Customer, EmployeOperation Employee, Paiement[] Payments, DateTime? InvoiceDate);
    private sealed record HistoricalCount(SessionInventaire Session, List<ComptageStock> Rows);
    private sealed record StockOperation(Lot Lot, string Type, Func<int> Reference, int Delta, DateTime Date, EmployeOperation Employee);
}
