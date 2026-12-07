using Microsoft.EntityFrameworkCore;
using System.Data;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Services
{
    public class VenteService
    {
        private readonly ApplicationDbContext _context;

        public VenteService(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // CREATION D'UNE VENTE
        // ==========================================

        public async Task<int> CreerAsync(
            VenteViewModel model)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            await VerifierDonneesAsync(model);

            var lignes = await ConstruireLignesAsync(model);

            var vente = new Vente
            {
                DateVente = model.DateVente,

                IdUtilisateur = model.IdUtilisateur,

                IdClient = model.IdClient,

                Statut = "En attente",

                Lignes = lignes
            };

            vente.MontantTotal = vente.CalculerTotal();

            VerifierMontant(vente.MontantTotal);

            _context.Ventes.Add(vente);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return vente.IdVente;
        }

        // ==========================================
        // MODIFICATION D'UNE VENTE
        // ==========================================

        public async Task ModifierAsync(
            int id,
            VenteViewModel model)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var vente = await _context.Ventes
                .Include(v => v.Lignes)
                .FirstOrDefaultAsync(v => v.IdVente == id);

            if (vente == null)
                throw new InvalidOperationException(
                    "Vente introuvable.");

            if (vente.Statut != "En attente")
                throw new InvalidOperationException(
                    "Une vente validée ne peut plus être modifiée.");

            // Protection de l'auteur initial
            model.IdUtilisateur = vente.IdUtilisateur;

            await VerifierDonneesAsync(model);

            var nouvellesLignes =
                await ConstruireLignesAsync(model);

            vente.DateVente = model.DateVente;

            vente.IdClient = model.IdClient;

            _context.LignesVente.RemoveRange(
                vente.Lignes);

            vente.Lignes = nouvellesLignes;

            vente.MontantTotal = vente.CalculerTotal();

            VerifierMontant(vente.MontantTotal);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        // ==========================================
        // VALIDATION DE LA VENTE
        // ==========================================

        public async Task ValiderAsync(int id)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var vente = await _context.Ventes
                    .Include(v => v.Lignes)
                    .ThenInclude(l => l.Lot)
                    .FirstOrDefaultAsync(v =>
                        v.IdVente == id);

                if (vente == null)
                    throw new InvalidOperationException(
                        "Vente introuvable.");

                if (vente.Statut != "En attente")
                    throw new InvalidOperationException(
                        "Cette vente est déjà validée ou non modifiable.");

                if (!vente.Lignes.Any())
                    throw new InvalidOperationException(
                        "La vente ne contient aucune ligne.");

                bool utilisateurActif =
                    await _context.Utilisateurs.AnyAsync(u =>
                        u.IdUtilisateur == vente.IdUtilisateur &&
                        u.Statut == "Actif");

                if (!utilisateurActif)
                    throw new InvalidOperationException(
                        "L'utilisateur est invalide ou inactif.");

                // Vérification des lignes
                foreach (var ligne in vente.Lignes)
                {
                    if (ligne.Quantite <= 0)
                        throw new InvalidOperationException(
                            "Quantité invalide.");

                    if (ligne.PrixUnitaire <= 0)
                        throw new InvalidOperationException(
                            "Prix unitaire invalide.");

                    if (ligne.Lot.DatePeremption.Date
                        < DateTime.Today)
                    {
                        throw new InvalidOperationException(
                            $"Le lot {ligne.Lot.NumeroLot} est périmé.");
                    }
                }

                // Regroupement des quantités par lot
                var groupes = vente.Lignes
                    .GroupBy(l => l.IdLot);

                foreach (var groupe in groupes)
                {
                    var lot = groupe.First().Lot;

                    long quantiteTotale = groupe.Sum(
                        l => (long)l.Quantite);

                    if (lot.QuantiteStock < quantiteTotale)
                    {
                        throw new InvalidOperationException(
                            $"Stock insuffisant pour le lot " +
                            $"{lot.NumeroLot}. " +
                            $"Disponible : {lot.QuantiteStock}, " +
                            $"demandé : {quantiteTotale}.");
                    }
                }

                VerifierMontant(vente.CalculerTotal());

                // Diminution automatique du stock
                foreach (var groupe in groupes)
                {
                    var lot = groupe.First().Lot;

                    long quantiteTotale = groupe.Sum(
                        l => (long)l.Quantite);

                    lot.QuantiteStock -= (int)quantiteTotale;
                }

                // Validation métier
                vente.Valider();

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
        // SUPPRESSION D'UNE VENTE
        // ==========================================

        public async Task SupprimerAsync(int id)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var vente = await _context.Ventes
                .Include(v => v.Lignes)
                .FirstOrDefaultAsync(v => v.IdVente == id);

            if (vente == null)
                throw new InvalidOperationException(
                    "Vente introuvable.");

            if (vente.Statut != "En attente")
                throw new InvalidOperationException(
                    "Impossible de supprimer une vente validée.");

            bool possedePaiements =
                await _context.Paiements.AnyAsync(p =>
                    p.IdVente == id);

            if (possedePaiements)
                throw new InvalidOperationException(
                    "Cette vente possède des paiements.");

            _context.LignesVente.RemoveRange(
                vente.Lignes);

            _context.Ventes.Remove(vente);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        // ==========================================
        // CONSTRUCTION DES LIGNES DE VENTE
        // ==========================================

        private async Task<List<LigneVente>>
            ConstruireLignesAsync(VenteViewModel model)
        {
            var lignes = new List<LigneVente>();

            var groupes = model.Lignes
                .GroupBy(l => l.IdLot);

            foreach (var groupe in groupes)
            {
                var lot = await _context.Lots
                    .Include(l => l.Medicament)
                    .FirstOrDefaultAsync(l =>
                        l.IdLot == groupe.Key);

                if (lot == null)
                    throw new InvalidOperationException(
                        "Lot introuvable.");

                if (lot.DatePeremption.Date < DateTime.Today)
                    throw new InvalidOperationException(
                        $"Le lot {lot.NumeroLot} est périmé.");

                long quantiteTotale = groupe.Sum(
                    l => (long)l.Quantite);

                if (quantiteTotale > lot.QuantiteStock)
                {
                    throw new InvalidOperationException(
                        $"Stock insuffisant pour " +
                        $"{lot.Medicament.Nom}. " +
                        $"Disponible : {lot.QuantiteStock}.");
                }

                if (lot.Medicament.PrixVente <= 0)
                    throw new InvalidOperationException(
                        "Le prix de vente est invalide.");

                lignes.Add(new LigneVente
                {
                    IdLot = lot.IdLot,

                    Quantite = (int)quantiteTotale,

                    PrixUnitaire =
                        lot.Medicament.PrixVente
                });
            }

            return lignes;
        }

        // ==========================================
        // VERIFICATION DES DONNEES
        // ==========================================

        private async Task VerifierDonneesAsync(
            VenteViewModel model)
        {
            if (model.Lignes == null ||
                !model.Lignes.Any())
            {
                throw new InvalidOperationException(
                    "Ajoutez au moins un article.");
            }

            if (model.DateVente == default ||
                model.DateVente.Date > DateTime.Today)
            {
                throw new InvalidOperationException(
                    "La date de vente est invalide.");
            }

            bool utilisateurExiste =
                await _context.Utilisateurs.AnyAsync(u =>
                    u.IdUtilisateur == model.IdUtilisateur &&
                    u.Statut == "Actif");

            if (!utilisateurExiste)
                throw new InvalidOperationException(
                    "Utilisateur invalide ou inactif.");

            if (model.IdClient.HasValue)
            {
                bool clientExiste =
                    await _context.Clients.AnyAsync(c =>
                        c.IdClient == model.IdClient.Value);

                if (!clientExiste)
                    throw new InvalidOperationException(
                        "Client introuvable.");
            }

            foreach (var ligne in model.Lignes)
            {
                if (ligne.IdLot <= 0)
                    throw new InvalidOperationException(
                        "Veuillez sélectionner un lot.");

                if (ligne.Quantite <= 0)
                    throw new InvalidOperationException(
                        "La quantité doit être positive.");
            }
        }

        // ==========================================
        // VERIFICATION DU MONTANT SQL SERVER
        // ==========================================

        private static void VerifierMontant(decimal montant)
        {
            if (montant <= 0 ||
                montant > 9999999999999999.99m)
            {
                throw new InvalidOperationException(
                    "Le montant total de la vente est invalide.");
            }
        }
    }
}