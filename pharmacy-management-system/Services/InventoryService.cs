using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;

namespace pharmacy_management_system.Services;

public sealed class InventoryService(ApplicationDbContext db)
{
    public IQueryable<MedicineStock> Medicines(DateTime today)
    {
        var totals = db.Lots.Where(lot => lot.DatePeremption >= today && lot.QuantiteStock > 0)
            .GroupBy(lot => lot.IdMedicament)
            .Select(group => new
            {
                Id = group.Key,
                Units = group.Sum(lot => (long?)lot.QuantiteStock),
                NextExpiry = group.Min(lot => (DateTime?)lot.DatePeremption)
            });

        return from medicine in db.Medicaments.AsNoTracking()
               join total in totals on medicine.IdMedicament equals total.Id into stock
               from total in stock.DefaultIfEmpty()
               select new MedicineStock
               {
                   Id = medicine.IdMedicament, Name = medicine.Nom, Barcode = medicine.CodeBarres,
                   Category = medicine.Categorie.Libelle, Price = medicine.PrixVente,
                   Threshold = medicine.SeuilAlerte, Units = total.Units ?? 0, NextExpiry = total.NextExpiry
               };
    }

    public Task<long> CountAlertsAsync(int employe, bool includeStock = true, bool includePayments = false) =>
        Notifications(DateTime.Today, 30, employe, "non-lu", includeStock, includePayments).LongCountAsync();

    private IQueryable<NotificationRow> Notifications(DateTime today, int days, int employe, string? filter,
        bool includeStock, bool includePayments)
    {
        var medicines = Medicines(today).Where(item => item.Units == 0 || item.Units <= item.Threshold)
            .Select(item => new
            {
                item.Id, item.Name, Number = "", Expiry = (DateTime?)null,
                item.Units, item.Threshold, Balance = 0m, Priority = item.Units == 0 ? 1 : 2
            });
        var lots = db.Lots.AsNoTracking()
            .Where(lot => lot.QuantiteStock > 0 && lot.DatePeremption < today.AddDays(days + 1))
            .Select(lot => new
            {
                Id = lot.IdLot, Name = lot.Medicament.Nom, Number = lot.NumeroLot, Expiry = (DateTime?)lot.DatePeremption,
                Units = (long)lot.QuantiteStock, Threshold = 0, Balance = 0m, Priority = lot.DatePeremption < today ? 0 : 3
            });

        var stock = medicines.Concat(lots);
        var source = includeStock ? stock : stock.Where(_ => false);
        if (includePayments)
        {
            var sales = db.Ventes.AsNoTracking().Where(sale => sale.Statut == "Valide" && sale.DateVente < today.AddDays(1));
            if (!includeStock)
                sales = sales.Where(sale => sale.IdUtilisateur == employe);
            var receivables = db.Positions(sales).Where(sale => sale.Net > sale.Encaisse).Select(sale => new
            {
                sale.Id, Name = sale.Client, Number = "", Expiry = (DateTime?)null,
                Units = 0L, Threshold = 0, Balance = sale.Net - sale.Encaisse, Priority = 4
            });
            source = includeStock ? source.Concat(receivables) : receivables;
        }

        var query = source
            .Select(row => new
            {
                Row = row, Key = row.Priority == 4 ? "4:" + row.Id + ":" + row.Balance.ToString() :
                    row.Priority + ":" + row.Id + ":" + row.Units + ":" + (row.Expiry == null ? "" : row.Expiry.Value.ToString())
            }).Select(item => new NotificationRow
            {
                Id = item.Row.Id, Name = item.Row.Name, Number = item.Row.Number, Expiry = item.Row.Expiry, Key = item.Key,
                Units = item.Row.Units, Threshold = item.Row.Threshold, Balance = item.Row.Balance, Priority = item.Row.Priority,
                Read = db.NotificationsLues.Any(mark => mark.EmployeId == employe && mark.Cle == item.Key)
            });

        return filter switch
        {
            "lu" => query.Where(row => row.Read),
            "non-lu" => query.Where(row => !row.Read),
            _ => query
        };
    }

    public async Task<IReadOnlyList<InventoryAlert>> AlertsAsync(DateTime today, int days, int limit, int offset = 0,
        int employe = 0, string? filter = null, bool includeStock = true, bool includePayments = false)
    {
        var rows = await Notifications(today, days, employe, filter, includeStock, includePayments)
            .OrderBy(row => row.Priority).ThenBy(row => row.Expiry).ThenBy(row => row.Units)
            .ThenBy(row => row.Name).ThenBy(row => row.Id).Skip(offset).Take(limit)
            .ToListAsync();
        return rows.Select(row => row switch
        {
            { Priority: 4 } => new InventoryAlert("Ventes", row.Id, $"Vente n° {row.Id} · {row.Name}",
                $"Solde de {NovaPdf.Money(row.Balance)}", "Paiement en attente", "warning", row.Key, row.Read),
            { Expiry: { } expiry } => new InventoryAlert("Lots", row.Id, row.Name, $"Lot {row.Number} · {expiry:dd/MM/yyyy}",
                row.Priority == 0 ? "Périmé" : "Péremption proche", row.Priority == 0 ? "danger" : "warning", row.Key, row.Read),
            _ => new InventoryAlert("Medicaments", row.Id, row.Name, $"{row.Units:N0} unités · seuil de {row.Threshold:N0}",
                row.Priority == 1 ? "Rupture de stock" : "Stock faible", row.Priority == 1 ? "danger" : "warning", row.Key, row.Read)
        }).ToList();
    }

    public async Task LireAsync(int employee, int days, string? key, bool read, bool includeStock = true, bool includePayments = false)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var alerts = Notifications(DateTime.Today, days, employee, read ? "non-lu" : "lu", includeStock, includePayments);
        if (key is not null)
            alerts = alerts.Where(row => row.Key == key);
        var keys = await alerts.Select(row => row.Key).Distinct().ToListAsync();
        if (read)
        {
            db.NotificationsLues.AddRange(keys.Select(value => new Models.NotificationLue
            {
                EmployeId = employee, Cle = value, Date = DateTime.Now
            }));
            await db.SaveChangesAsync();
        }
        else if (key is not null && keys.Count == 1)
        {
            await db.NotificationsLues.Where(row => row.EmployeId == employee && row.Cle == key).ExecuteDeleteAsync();
        }
        await transaction.CommitAsync();
    }

    private sealed class NotificationRow
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
        public string Number { get; init; } = "";
        public string Key { get; init; } = "";
        public DateTime? Expiry { get; init; }
        public long Units { get; init; }
        public int Threshold { get; init; }
        public decimal Balance { get; init; }
        public int Priority { get; init; }
        public bool Read { get; init; }
    }
}

public sealed class MedicineStock
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Barcode { get; init; } = "";
    public string Category { get; init; } = "";
    public decimal Price { get; init; }
    public int Threshold { get; init; }
    public long Units { get; init; }
    public DateTime? NextExpiry { get; init; }
}

public sealed record InventoryAlert(string Controller, int Id, string Title, string Detail, string Status, string Tone,
    string Key = "", bool Read = false);
