using Microsoft.EntityFrameworkCore;
using System.Data;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Services
{
    public class ApprovisionnementService
    {
        private readonly ApplicationDbContext _context;

        public ApprovisionnementService(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // CREATION
        // ==========================================

        public async Task<int> CreerAsync(
            ApprovisionnementViewModel model)
        {
            await VerifierDonneesAsync(model);

            var approvisionnement = new Approvisionnement
            {
                DateApprovisionnement =
                    model.DateApprovisionnement,

                IdFournisseur = model.IdFournisseur,

                IdUtilisateur = model.IdUtilisateur,

                Statut = "En attente",

                Lignes = model.Lignes.Select(l =>
                    new LigneApprovisionnement
                    {
                        IdLot = l.IdLot,
                        Quantite = l.Quantite,
                        PrixAchat = l.PrixAchat
                    }).ToList()
            };

            _context.Approvisionnements.Add(
                approvisionnement);

            await _context.SaveChangesAsync();

            return approvisionnement.IdApprovisionnement;
        }

        // ==========================================
        // MODIFICATION
        // ==========================================

        public async Task ModifierAsync(
            int id,
            ApprovisionnementViewModel model)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var approvisionnement =
                await _context.Approvisionnements
                    .Include(a => a.Lignes)
                    .FirstOrDefaultAsync(a =>
                        a.IdApprovisionnement == id);

            if (approvisionnement == null)
                throw new InvalidOperationException(
                    "Approvisionnement introuvable.");

            if (approvisionnement.Statut != "En attente")
                throw new InvalidOperationException(
                    "Cet approvisionnement ne peut plus être modifié.");

            // Protection de l'auteur initial
            model.IdUtilisateur =
                approvisionnement.IdUtilisateur;

            await VerifierDonneesAsync(model);

            approvisionnement.DateApprovisionnement =
                model.DateApprovisionnement;

            approvisionnement.IdFournisseur =
                model.IdFournisseur;

            _context.LignesApprovisionnement.RemoveRange(
                approvisionnement.Lignes);

            approvisionnement.Lignes =
                model.Lignes.Select(l =>
                    new LigneApprovisionnement
                    {
                        IdLot = l.IdLot,
                        Quantite = l.Quantite,
                        PrixAchat = l.PrixAchat
                    }).ToList();

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        // ==========================================
        // VALIDATION ET MISE A JOUR DU STOCK
        // ==========================================

        public async Task ValiderAsync(int id, EmployeOperation employe)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var approvisionnement =
                    await _context.Approvisionnements
                        .Include(a => a.Lignes)
                        .ThenInclude(l => l.Lot)
                        .ThenInclude(l => l.Medicament)
                        .FirstOrDefaultAsync(a =>
                            a.IdApprovisionnement == id);

                if (approvisionnement == null)
                    throw new InvalidOperationException(
                        "Approvisionnement introuvable.");

                if (approvisionnement.Statut != "En attente")
                    throw new InvalidOperationException(
                        "Cet approvisionnement ne peut plus être validé.");

                if (!approvisionnement.Lignes.Any())
                    throw new InvalidOperationException(
                        "Aucune ligne d'approvisionnement.");

                // Vérification des lignes
                foreach (var ligne in approvisionnement.Lignes)
                {
                    if (ligne.Quantite <= 0)
                        throw new InvalidOperationException(
                            "Quantité invalide.");

                    if (ligne.PrixAchat <= 0)
                        throw new InvalidOperationException(
                            "Prix d'achat invalide.");

                    if (ligne.Lot.DatePeremption.Date
                        < DateTime.Today)
                        throw new InvalidOperationException(
                            "Impossible d'approvisionner un lot périmé.");
                }

                // Augmentation automatique du stock
                foreach (var ligne in approvisionnement.Lignes)
                {
                    ligne.Lot.QuantiteStock = checked(
                        ligne.Lot.QuantiteStock + ligne.Quantite);
                    _context.Stock(ligne.Lot, OperationsLog.Approvisionnement, approvisionnement.IdApprovisionnement,
                        ligne.Quantite, employe);
                }

                approvisionnement.Valider();

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();

                _context.ChangeTracker.Clear();

                throw;
            }
        }

        // ==========================================
        // SUPPRESSION
        // ==========================================

        public async Task SupprimerAsync(int id)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var approvisionnement =
                await _context.Approvisionnements
                    .Include(a => a.Lignes)
                    .FirstOrDefaultAsync(a =>
                        a.IdApprovisionnement == id);

            if (approvisionnement == null)
                throw new InvalidOperationException(
                    "Approvisionnement introuvable.");

            if (approvisionnement.Statut != "En attente")
                throw new InvalidOperationException(
                    "Impossible de supprimer un approvisionnement validé.");

            _context.LignesApprovisionnement.RemoveRange(
                approvisionnement.Lignes);

            _context.Approvisionnements.Remove(
                approvisionnement);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        // ==========================================
        // VERIFICATION DES DONNEES
        // ==========================================

        private async Task VerifierDonneesAsync(
            ApprovisionnementViewModel model)
        {
            if (model.Lignes == null ||
                !model.Lignes.Any())
                throw new InvalidOperationException(
                    "Ajoutez au moins une ligne.");

            bool fournisseurExiste =
                await _context.Fournisseurs.AnyAsync(f =>
                    f.IdFournisseur == model.IdFournisseur);

            if (!fournisseurExiste)
                throw new InvalidOperationException(
                    "Fournisseur invalide.");

            bool utilisateurExiste =
                await _context.Utilisateurs.AnyAsync(u =>
                    u.IdUtilisateur == model.IdUtilisateur &&
                    u.Statut == "Actif");

            if (!utilisateurExiste)
                throw new InvalidOperationException(
                    "Utilisateur invalide ou inactif.");

            foreach (var ligne in model.Lignes)
            {
                if (ligne.Quantite <= 0)
                    throw new InvalidOperationException(
                        "La quantité doit être positive.");

                if (ligne.PrixAchat <= 0)
                    throw new InvalidOperationException(
                        "Le prix d'achat doit être positif.");

                bool lotExiste =
                    await _context.Lots.AnyAsync(l =>
                        l.IdLot == ligne.IdLot &&
                        l.DatePeremption >= DateTime.Today);

                if (!lotExiste)
                    throw new InvalidOperationException(
                        "Lot introuvable ou périmé.");
            }
        }
    }
}
