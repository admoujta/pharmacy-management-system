using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.ViewModels
{
    public class LigneApprovisionnementViewModel
    {
        [Required]
        [Range(1, int.MaxValue,
            ErrorMessage = "Veuillez sélectionner un lot.")]
        public int IdLot { get; set; }

        [Required]
        [Range(1, int.MaxValue,
            ErrorMessage = "La quantité doit être positive.")]
        public int Quantite { get; set; } = 1;

        [Required]
        [Range(typeof(decimal), "0.01", "9999999999999999.99",
            ErrorMessage = "Le prix d'achat doit être positif.")]
        public decimal PrixAchat { get; set; }

        public decimal SousTotal => Quantite * PrixAchat;
    }
}