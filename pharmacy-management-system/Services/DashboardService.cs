using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Services;

public sealed class DashboardService(ApplicationDbContext db, InventoryService inventory)
{
    public async Task<DashboardViewModel> LoadAsync(DashboardPeriod period, DateTime today, bool canManageStock)
    {
        var tomorrow = today.AddDays(1);
        var end = period.End.AddDays(1);
        var weekStart = today.AddDays(-((int)today.DayOfWeek + 6) % 7);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var sales = db.Ventes.AsNoTracking().Where(sale => sale.Statut == "Valide");
        var receipts = db.Paiements.AsNoTracking().Where(payment => payment.Vente.Statut == "Valide");
        var periodSales = sales.Where(sale => sale.DateVente >= period.Start && sale.DateVente < end);

        var daily = await sales.Where(sale => sale.DateVente >= (weekStart < monthStart ? weekStart : monthStart)
                && sale.DateVente < tomorrow)
            .GroupBy(sale => sale.DateVente.Date)
            .Select(group => new { Day = group.Key, Count = group.Count(), Total = group.Sum(sale => sale.MontantTotal) }).ToListAsync();
        var trend = await periodSales.GroupBy(sale => sale.DateVente.Date)
            .Select(group => new { Day = group.Key, Count = group.Count(), Total = group.Sum(sale => sale.MontantTotal) })
            .ToDictionaryAsync(item => item.Day);
        var points = Enumerable.Range(0, (period.End - period.Start).Days + 1).Select(offset =>
        {
            var day = period.Start.AddDays(offset);
            var entry = trend.GetValueOrDefault(day);
            return new DashboardDay(day.ToString("dd/MM/yy"), entry?.Total ?? 0m, entry?.Count ?? 0);
        }).ToList();

        // Group scalar SQL expressions before projecting chart labels or applying display formatting.
        var lines = from line in db.LignesVente.AsNoTracking()
                    join sale in periodSales on line.IdVente equals sale.IdVente
                    select new { line.Lot.IdMedicament, line.Lot.Medicament.Nom,
                        line.Lot.Medicament.IdCategorie, line.Lot.Medicament.Categorie.Libelle,
                        line.Quantite, line.PrixUnitaire };
        var categories = await lines.GroupBy(line => new { line.IdCategorie, line.Libelle })
            .Select(group => new { Label = group.Key.Libelle, Amount = group.Sum(line => line.Quantite * line.PrixUnitaire) })
            .OrderByDescending(item => item.Amount).ThenBy(item => item.Label).ToListAsync();
        var best = await lines.GroupBy(line => new { line.IdMedicament, line.Nom })
            .Select(group => new { Label = group.Key.Nom, Quantity = group.Sum(line => (long)line.Quantite) })
            .OrderByDescending(item => item.Quantity).ThenBy(item => item.Label).Take(8).ToListAsync();
        var methods = await receipts.Where(payment => payment.DatePaiement >= period.Start && payment.DatePaiement < end)
            .GroupBy(payment => payment.ModePaiement)
            .Select(group => new { Label = group.Key, Amount = group.Sum(payment => payment.Montant) }).ToListAsync();

        var outstanding = await db.Positions(sales).Where(sale => sale.Net > sale.Encaisse)
            .SumAsync(sale => sale.Net - sale.Encaisse);

        var stock = await inventory.Medicines(today).GroupBy(_ => 1)
            .Select(group => new
            {
                Medicines = group.Count(),
                Units = group.Sum(item => item.Units),
                Out = group.Count(item => item.Units == 0),
                Low = group.Count(item => item.Units > 0 && item.Units <= item.Threshold)
            }).SingleOrDefaultAsync();
        var day31 = today.AddDays(31);
        var day61 = today.AddDays(61);
        var day91 = today.AddDays(91);
        var expiry = await db.Lots.AsNoTracking()
            .Where(lot => lot.QuantiteStock > 0 && lot.DatePeremption < day91)
            .GroupBy(lot => lot.DatePeremption < today ? 0 : lot.DatePeremption < day31 ? 30 : lot.DatePeremption < day61 ? 60 : 90)
            .Select(group => new { Days = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Days, group => group.Count);

        return new DashboardViewModel
        {
            Period = period,
            GestionStock = canManageStock,
            VentesJour = daily.Where(item => item.Day == today).Sum(item => item.Total),
            NombreVentesJour = daily.Where(item => item.Day == today).Sum(item => item.Count),
            VentesSemaine = daily.Where(item => item.Day >= weekStart).Sum(item => item.Total),
            VentesMois = daily.Where(item => item.Day >= monthStart).Sum(item => item.Total),
            PaiementsCollectes = methods.Sum(item => item.Amount),
            ResteARecevoir = outstanding,
            NombreMedicaments = stock?.Medicines ?? 0,
            StockDisponible = stock?.Units ?? 0,
            NombreClients = await db.Clients.CountAsync(),
            Ruptures = stock?.Out ?? 0,
            StockFaible = stock?.Low ?? 0,
            LotsPerimes = expiry.GetValueOrDefault(0),
            Expirations30 = expiry.GetValueOrDefault(30),
            Expirations60 = expiry.GetValueOrDefault(60),
            Expirations90 = expiry.GetValueOrDefault(90),
            VentesParJour = points,
            RevenusParCategorie = categories.Select(item => new DashboardPoint(item.Label, item.Amount)).ToList(),
            MeilleuresVentes = best.Select(item => new DashboardPoint(item.Label, item.Quantity)).ToList(),
            ModesPaiement = methods.Select(item => new DashboardPoint(item.Label == "Especes" ? "Espèces" : item.Label, item.Amount)).ToList(),
            VentesRecentes = await sales.OrderByDescending(sale => sale.DateVente).ThenByDescending(sale => sale.IdVente).Take(5)
                .Select(sale => new DashboardTransaction(sale.IdVente, sale.DateVente,
                    sale.Client == null ? "Client de passage" : sale.Client.Nom + " " + sale.Client.Prenom,
                    sale.MontantTotal, sale.Statut)).ToListAsync(),
            ApprovisionnementsRecents = canManageStock ? await db.Approvisionnements.AsNoTracking()
                .OrderByDescending(order => order.DateApprovisionnement).ThenByDescending(order => order.IdApprovisionnement).Take(5)
                .Select(order => new DashboardTransaction(order.IdApprovisionnement, order.DateApprovisionnement,
                    order.Fournisseur.Nom, order.Lignes.Sum(line => (decimal?)(line.Quantite * line.PrixAchat)) ?? 0m, order.Statut))
                .ToListAsync() : [],
            Alerts = canManageStock ? await inventory.AlertsAsync(today, 30, 5) : []
        };
    }
}
