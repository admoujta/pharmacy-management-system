using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.ViewModels
{
    public class PaiementViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Veuillez sélectionner une vente.")]
        public int IdVente { get; set; }

        [Required]
        [Range(typeof(decimal), "0.01", "9999999999999999.99",
            ErrorMessage = "Le montant doit être positif.")]
        public decimal Montant { get; set; }

        [Required(
            ErrorMessage = "Veuillez sélectionner un mode de paiement.")]
        public string ModePaiement { get; set; }
            = string.Empty;
    }
}