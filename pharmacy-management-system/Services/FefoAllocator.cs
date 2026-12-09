using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services;

public static class FefoAllocator
{
    public static IReadOnlyList<(Lot Lot, int Quantite)> Allouer(IEnumerable<Lot> lots, long demande, DateTime today)
    {
        if (demande <= 0)
            throw new InvalidOperationException("La quantité demandée doit être positive.");

        var allocations = new List<(Lot Lot, int Quantite)>();
        foreach (var lot in lots.Where(lot => lot.DatePeremption.Date >= today.Date && lot.QuantiteStock > 0)
            .OrderBy(lot => lot.DatePeremption).ThenBy(lot => lot.IdLot))
        {
            var quantite = (int)Math.Min(demande, lot.QuantiteStock);
            allocations.Add((lot, quantite));
            demande -= quantite;
            if (demande == 0)
                return allocations;
        }
        throw new InvalidOperationException("Stock non périmé insuffisant pour la quantité demandée.");
    }
}
