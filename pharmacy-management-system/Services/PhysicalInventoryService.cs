using System.Data;
using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services;

public sealed class PhysicalInventoryService(ApplicationDbContext db)
{
    public async Task<int> OuvrirAsync(string libelle, int? medicament, EmployeOperation employee)
    {
        if (string.IsNullOrWhiteSpace(libelle) || libelle.Trim().Length > 120)
            throw new InvalidOperationException("Indiquez un libellé de 120 caractères maximum.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var session = new SessionInventaire
        {
            Libelle = libelle.Trim(), Ouverture = DateTime.Now, AuteurId = employee.Id, Auteur = employee.NomJournal,
            Comptages = await db.Lots.AsNoTracking().Where(lot => medicament == null || lot.IdMedicament == medicament)
                .Select(lot => new ComptageStock
                {
                    IdLot = lot.IdLot, Attendu = lot.QuantiteStock,
                    Produit = lot.Medicament.Nom.Length > 160 ? lot.Medicament.Nom.Substring(0, 160) : lot.Medicament.Nom,
                    Lot = lot.NumeroLot.Length > 100 ? lot.NumeroLot.Substring(0, 100) : lot.NumeroLot,
                    DernierMouvement = db.MouvementsStock.Where(move => move.IdLot == lot.IdLot).Max(move => (long?)move.Id) ?? 0
                }).ToListAsync()
        };
        if (session.Comptages.Count == 0)
            throw new InvalidOperationException("Aucun lot dans le périmètre de comptage.");

        db.SessionsInventaire.Add(session);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return session.Id;
    }

    public async Task CompterAsync(int id, int lot, int quantite, EmployeOperation employee)
    {
        if (quantite < 0)
            throw new InvalidOperationException("La quantité comptée doit être positive ou nulle.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var count = await db.ComptagesStock.SingleOrDefaultAsync(item => item.SessionInventaireId == id && item.IdLot == lot &&
            db.SessionsInventaire.Any(session => session.Id == id && session.Statut == "Ouvert"));
        if (count is null)
            throw new InvalidOperationException("Ce lot ne peut plus être compté dans cette session.");

        count.Compte = quantite;
        count.CompteurId = employee.Id;
        count.Compteur = employee.NomJournal;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task CloreAsync(int id, bool appliquer, EmployeOperation employee)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var session = await db.SessionsInventaire.Include(item => item.Comptages)
            .SingleOrDefaultAsync(item => item.Id == id && item.Statut == "Ouvert");
        if (session is null)
            throw new InvalidOperationException("Cette session est déjà clôturée ou introuvable.");
        if (appliquer)
            await AppliquerAsync(session, employee);

        session.Statut = appliquer ? "Validé" : "Annulé";
        session.Cloture = DateTime.Now;
        session.ValidateurId = employee.Id;
        session.Validateur = employee.NomJournal;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task AppliquerAsync(SessionInventaire session, EmployeOperation employee)
    {
        if (session.Comptages.Any(row => row.Compte is null))
            throw new InvalidOperationException("Saisissez tous les comptages avant de valider.");
        var ids = session.Comptages.Select(row => row.IdLot).ToArray();
        var lots = await db.Lots.Include(lot => lot.Medicament).Where(lot => ids.Contains(lot.IdLot))
            .ToDictionaryAsync(lot => lot.IdLot);
        var latest = await db.MouvementsStock.Where(move => ids.Contains(move.IdLot))
            .GroupBy(move => move.IdLot).Select(group => new { Lot = group.Key, Dernier = group.Max(move => move.Id) })
            .ToDictionaryAsync(row => row.Lot, row => row.Dernier);

        foreach (var row in session.Comptages)
        {
            if (!lots.TryGetValue(row.IdLot, out var lot) || lot.QuantiteStock != row.Attendu ||
                latest.GetValueOrDefault(row.IdLot) != row.DernierMouvement)
                throw new InvalidOperationException($"Le lot {row.Lot} a changé depuis l’ouverture. Annulez cette session et ouvrez un nouveau comptage.");

            var delta = row.Compte!.Value - row.Attendu;
            if (delta == 0)
                continue;

            lot.QuantiteStock = row.Compte.Value;
            db.Stock(lot, OperationsLog.Inventaire, session.Id, delta, employee);
        }
    }
}
