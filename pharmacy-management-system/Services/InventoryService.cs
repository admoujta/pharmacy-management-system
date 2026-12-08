using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;

namespace pharmacy_management_system.Services;

public sealed class InventoryService(ApplicationDbContext db)
{
    public IQueryable<MedicineStock> Medicines(DateTime today)
    {
        var totals = db.Lots.Where(lot => lot.DatePeremption >= today && lot.QuantiteStock > 0)
            .GroupBy(lot => lot.IdMedicament)
            .Select(group => new { Id = group.Key, Units = group.Sum(lot => (long?)lot.QuantiteStock) });

        return from medicine in db.Medicaments.AsNoTracking()
               join total in totals on medicine.IdMedicament equals total.Id into stock
               from total in stock.DefaultIfEmpty()
               select new MedicineStock
               {
                   Id = medicine.IdMedicament, Name = medicine.Nom, Barcode = medicine.CodeBarres,
                   Category = medicine.Categorie.Libelle, Price = medicine.PrixVente,
                   Threshold = medicine.SeuilAlerte, Units = total.Units ?? 0
               };
    }

    public async Task<long> CountAlertsAsync()
    {
        var today = DateTime.Today;
        var medicineAlerts = await Medicines(today).CountAsync(item => item.Units <= item.Threshold);
        var lotAlerts = await db.Lots.CountAsync(lot => lot.QuantiteStock > 0 && lot.DatePeremption < today.AddDays(31));
        return (long)medicineAlerts + lotAlerts;
    }

    public async Task<IReadOnlyList<InventoryAlert>> AlertsAsync(DateTime today, int days, int limit)
    {
        var medicineAlerts = await Medicines(today)
            .Where(item => item.Units <= item.Threshold)
            .OrderBy(item => item.Units).ThenBy(item => item.Name).ThenBy(item => item.Id).Take(limit)
            .ToListAsync();
        var lotAlerts = await db.Lots.AsNoTracking()
            .Where(lot => lot.QuantiteStock > 0 && lot.DatePeremption < today.AddDays(days + 1))
            .OrderBy(lot => lot.DatePeremption).ThenBy(lot => lot.IdLot).Take(limit)
            .Select(lot => new { lot.IdLot, lot.NumeroLot, lot.Medicament.Nom, lot.DatePeremption, lot.QuantiteStock })
            .ToListAsync();

        return lotAlerts.Where(lot => lot.DatePeremption < today).Select(lot =>
                new InventoryAlert("Lots", lot.IdLot, lot.Nom, $"Lot {lot.NumeroLot} · {lot.DatePeremption:dd/MM/yyyy}", "Périmé", "danger"))
            .Concat(medicineAlerts.Select(item => new InventoryAlert("Medicaments", item.Id, item.Name,
                $"{item.Units:N0} unités · seuil de {item.Threshold:N0}", item.Units == 0 ? "Rupture de stock" : "Stock faible",
                item.Units == 0 ? "danger" : "warning")))
            .Concat(lotAlerts.Where(lot => lot.DatePeremption >= today).Select(lot =>
                new InventoryAlert("Lots", lot.IdLot, lot.Nom, $"Lot {lot.NumeroLot} · {lot.DatePeremption:dd/MM/yyyy}",
                    "Péremption proche", "warning")))
            .Take(limit).ToList();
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
}

public sealed record InventoryAlert(string Controller, int Id, string Title, string Detail, string Status, string Tone);
