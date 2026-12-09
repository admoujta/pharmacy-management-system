using System.Data;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Services;

public sealed class ReturnsService(ApplicationDbContext db)
{
    public async Task<int> EnregistrerAsync(ReturnInput input, EmployeOperation employee)
    {
        if (input.Quantite <= 0 || string.IsNullOrWhiteSpace(input.Motif) || input.Motif.Trim().Length > 250)
            throw new InvalidOperationException("Renseignez une quantité positive et un motif de retour.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var line = await db.LignesVente.Include(item => item.Vente).Include(item => item.Lot).ThenInclude(lot => lot.Medicament)
            .SingleOrDefaultAsync(item => item.IdLigneVente == input.Ligne && item.IdVente == input.Vente && item.Vente.Statut == "Valide");
        if (line is null)
            throw new InvalidOperationException("Sélectionnez un article d’une vente validée.");

        var returned = await db.RetoursVente.Where(item => item.IdLigneVente == input.Ligne).SumAsync(item => (long)item.Quantite);
        if (input.Quantite > line.Quantite - returned || line.PrixUnitaire <= 0)
            throw new InvalidOperationException("La quantité dépasse le nombre d’articles encore retournables.");

        var balance = await db.BalanceAsync(input.Vente, line.Vente.MontantTotal);
        var credit = input.Quantite * line.PrixUnitaire;
        if (credit > balance.Net || balance.Reste < 0)
            throw new InvalidOperationException("La situation financière de la vente doit être régularisée.");

        var refund = balance.Rembourser(credit);
        if (refund > 0 && input.Mode is not ("Especes" or "Carte" or "Virement"))
            throw new InvalidOperationException("Sélectionnez le mode de remboursement.");

        var item = new RetourVente
        {
            IdVente = input.Vente, IdLigneVente = input.Ligne, IdLot = line.IdLot,
            Produit = OperationsLog.Limiter(line.Lot.Medicament.Nom, 160), Lot = OperationsLog.Limiter(line.Lot.NumeroLot, 100),
            Quantite = input.Quantite, Avoir = credit, Remboursement = refund, Mode = refund > 0 ? input.Mode : null,
            Motif = input.Motif.Trim(), Date = DateTime.Now, EmployeId = employee.Id, Employe = employee.NomJournal
        };
        db.RetoursVente.Add(item);
        await db.SaveChangesAsync();
        db.Stock(line.Lot, OperationsLog.Quarantaine, item.Id, item.Quantite, employee);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return item.Id;
    }
}
