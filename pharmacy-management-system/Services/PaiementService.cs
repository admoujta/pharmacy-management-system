using Microsoft.EntityFrameworkCore;
using System.Data;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.ViewModels;

namespace pharmacy_management_system.Services
{
    public class PaiementService
    {
        private readonly ApplicationDbContext _context;

        private static readonly string[] ModesAutorises =
        {
            "Especes",
            "Carte",
            "Virement"
        };

        public PaiementService(ApplicationDbContext context)
        {
            _context = context;
        }

        // ENREGISTRER UN PAIEMENT
        public async Task<int> CreerAsync(
            PaiementViewModel model)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                // Vérification de la vente
                var vente = await _context.Ventes
                    .FirstOrDefaultAsync(v =>
                        v.IdVente == model.IdVente);

                if (vente == null)
                {
                    throw new InvalidOperationException(
                        "Vente introuvable.");
                }

                if (vente.Statut != "Valide")
                {
                    throw new InvalidOperationException(
                        "Seules les ventes validées peuvent être payées.");
                }

                // Vérification du montant
                if (model.Montant <= 0 ||
                    model.Montant > 9999999999999999.99m)
                {
                    throw new InvalidOperationException(
                        "Le montant du paiement est invalide.");
                }

                if (decimal.Round(model.Montant, 2)
                    != model.Montant)
                {
                    throw new InvalidOperationException(
                        "Le montant doit contenir au maximum deux décimales.");
                }

                // Vérification du mode de paiement
                if (!ModesAutorises.Contains(
                    model.ModePaiement))
                {
                    throw new InvalidOperationException(
                        "Mode de paiement invalide.");
                }

                // Calcul des paiements existants
                decimal montantPaye =
                    await _context.Paiements
                        .Where(p => p.IdVente == model.IdVente)
                        .SumAsync(p => (decimal?)p.Montant)
                        ?? 0m;

                decimal resteAPayer =
                    vente.MontantTotal - montantPaye;

                // Vérification du solde
                if (resteAPayer <= 0)
                {
                    throw new InvalidOperationException(
                        "Cette vente est déjà intégralement payée.");
                }

                if (model.Montant > resteAPayer)
                {
                    throw new InvalidOperationException(
                        $"Le montant dépasse le reste à payer : " +
                        $"{resteAPayer:N2} DH.");
                }

                // Création du paiement
                var paiement = new Paiement
                {
                    IdVente = model.IdVente,
                    Montant = model.Montant,
                    ModePaiement = model.ModePaiement,
                    DatePaiement = DateTime.Now
                };

                _context.Paiements.Add(paiement);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return paiement.IdPaiement;
            }
            catch
            {
                await transaction.RollbackAsync();

                _context.ChangeTracker.Clear();

                throw;
            }
        }

        // CALCULER LE MONTANT DEJA PAYE
        public async Task<decimal> CalculerMontantPayeAsync(
            int idVente)
        {
            return await _context.Paiements
                .Where(p => p.IdVente == idVente)
                .SumAsync(p => (decimal?)p.Montant)
                ?? 0m;
        }

        // CALCULER LE RESTE A PAYER
        public async Task<decimal> CalculerResteAPayerAsync(
            int idVente)
        {
            var vente = await _context.Ventes
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.IdVente == idVente);

            if (vente == null)
            {
                throw new InvalidOperationException(
                    "Vente introuvable.");
            }

            decimal montantPaye =
                await CalculerMontantPayeAsync(idVente);

            return vente.MontantTotal - montantPaye;
        }

        // DETERMINER LE STATUT DU PAIEMENT
        public async Task<string> ObtenirStatutPaiementAsync(
            int idVente)
        {
            var vente = await _context.Ventes
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.IdVente == idVente);

            if (vente == null)
            {
                throw new InvalidOperationException(
                    "Vente introuvable.");
            }

            decimal montantPaye =
                await CalculerMontantPayeAsync(idVente);

            if (montantPaye > vente.MontantTotal)
                return "Anomalie";

            if (montantPaye == 0)
                return "Non payee";

            if (montantPaye == vente.MontantTotal)
                return "Payee";

            return "Partiellement payee";
        }
    }
}