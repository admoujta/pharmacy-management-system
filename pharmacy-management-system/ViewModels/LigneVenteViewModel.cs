using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.ViewModels
{
    public class LigneVenteViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Veuillez sélectionner un lot.")]
        public int IdLot { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "La quantité doit être positive.")]
        public int Quantite { get; set; } = 1;
    }
}