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

        public async Task ValiderAsync(int id, EmployeOperation employe)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var vente = await _context.Ventes.Include(v => v.Lignes).ThenInclude(l => l.Lot)
                    .SingleOrDefaultAsync(v => v.IdVente == id);
                if (vente is null || vente.Statut != "En attente")
                    throw new InvalidOperationException("La vente est introuvable ou déjà validée.");

                if (!await _context.Utilisateurs.AnyAsync(u => u.IdUtilisateur == vente.IdUtilisateur && u.Statut == "Actif"))
                    throw new InvalidOperationException("L’auteur de la vente est inactif.");

                if (vente.Lignes.Count == 0 || vente.Lignes.Any(l => l.Quantite <= 0 || l.PrixUnitaire <= 0))
                    throw new InvalidOperationException("La vente ne contient pas de lignes valides.");

                var demandes = vente.Lignes.Select(l => (l.Lot.IdMedicament, l.PrixUnitaire, l.Quantite));
                var lignes = await AllouerAsync(demandes);
                var anciens = vente.Lignes.ToArray();
                vente.Lignes = lignes;
                _context.LignesVente.RemoveRange(anciens);
                VerifierMontant(vente.CalculerTotal());

                var ids = lignes.Select(line => line.IdLot).Distinct().ToArray();
                var lots = await _context.Lots.Include(lot => lot.Medicament)
                    .Where(lot => ids.Contains(lot.IdLot)).ToDictionaryAsync(lot => lot.IdLot);
                foreach (var groupe in lignes.GroupBy(l => l.IdLot))
                {
                    var lot = lots[groupe.Key];
                    var quantite = groupe.Sum(l => l.Quantite);
                    lot.QuantiteStock -= quantite;
                    _context.Stock(lot, OperationsLog.Vente, vente.IdVente, -quantite, employe);
                }

                vente.Valider();
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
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

        private async Task<List<LigneVente>> ConstruireLignesAsync(VenteViewModel model)
        {
            var ids = model.Lignes.Select(line => line.IdLot).Distinct().ToArray();
            var lots = await _context.Lots.AsNoTracking().Include(lot => lot.Medicament)
                .Where(lot => ids.Contains(lot.IdLot)).ToDictionaryAsync(lot => lot.IdLot);

            var demandes = new List<(int IdMedicament, decimal PrixUnitaire, int Quantite)>();
            foreach (var line in model.Lignes)
            {
                if (!lots.TryGetValue(line.IdLot, out var lot))
                    throw new InvalidOperationException("Lot introuvable.");
                if (lot.EstPerime())
                    throw new InvalidOperationException($"Le lot {lot.NumeroLot} est périmé.");
                if (lot.Medicament.PrixVente <= 0)
                    throw new InvalidOperationException("Le prix de vente est invalide.");

                demandes.Add((lot.IdMedicament, lot.Medicament.PrixVente, line.Quantite));
            }
            return await AllouerAsync(demandes);
        }

        private async Task<List<LigneVente>> AllouerAsync(IEnumerable<(int IdMedicament, decimal PrixUnitaire, int Quantite)> demandes)
        {
            var groups = demandes.GroupBy(line => (line.IdMedicament, line.PrixUnitaire)).ToList();
            var medicines = groups.Select(group => group.Key.IdMedicament).Distinct().ToArray();
            var today = DateTime.Today;
            var lots = await _context.Lots.AsNoTracking()
                .Where(lot => medicines.Contains(lot.IdMedicament) && lot.DatePeremption >= today && lot.QuantiteStock > 0)
                .ToListAsync();
            var byMedicine = lots.ToLookup(lot => lot.IdMedicament);
            var lines = new List<LigneVente>();
            foreach (var group in groups)
            {
                foreach (var allocation in FefoAllocator.Allouer(byMedicine[group.Key.IdMedicament],
                    group.Sum(line => (long)line.Quantite), today))
                {
                    allocation.Lot.QuantiteStock -= allocation.Quantite;
                    lines.Add(new LigneVente
                    {
                        IdLot = allocation.Lot.IdLot, PrixUnitaire = group.Key.PrixUnitaire, Quantite = allocation.Quantite
                    });
                }
            }
            return lines;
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
