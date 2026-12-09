using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services;

public sealed record SaleBalance(decimal Total, decimal Paiements, decimal Avoirs, decimal Remboursements)
{
    public decimal Net => Total - Avoirs;
    public decimal Encaisse => Paiements - Remboursements;
    public decimal Reste => Net - Encaisse;

    public decimal Rembourser(decimal avoir) => Math.Clamp(Encaisse - (Net - avoir), 0m, avoir);
}

public static class SaleAccounting
{
    public static async Task<SaleBalance> BalanceAsync(this ApplicationDbContext db, int vente, decimal total)
    {
        var payments = await db.Paiements.Where(row => row.IdVente == vente).SumAsync(row => row.Montant);
        var credits = await db.RetoursVente.Where(row => row.IdVente == vente).GroupBy(_ => 1)
            .Select(group => new { Avoir = group.Sum(row => row.Avoir), Remboursement = group.Sum(row => row.Remboursement) })
            .SingleOrDefaultAsync();
        return new SaleBalance(total, payments, credits?.Avoir ?? 0m, credits?.Remboursement ?? 0m);
    }

    public static IQueryable<SalePosition> Positions(this ApplicationDbContext db, IQueryable<Vente> ventes) =>
        ventes.Select(vente => new SalePosition
        {
            Id = vente.IdVente,
            Client = vente.Client == null ? "Client de passage" : vente.Client.Nom + " " + vente.Client.Prenom,
            Net = vente.MontantTotal - Convert.ToDecimal(db.RetoursVente.Where(row => row.IdVente == vente.IdVente).Sum(row => row.Avoir)),
            Encaisse = Convert.ToDecimal(db.Paiements.Where(row => row.IdVente == vente.IdVente).Sum(row => row.Montant))
                - Convert.ToDecimal(db.RetoursVente.Where(row => row.IdVente == vente.IdVente).Sum(row => row.Remboursement))
        });
}

public sealed class SalePosition
{
    public int Id { get; init; }
    public string Client { get; init; } = "";
    public decimal Net { get; init; }
    public decimal Encaisse { get; init; }
}
