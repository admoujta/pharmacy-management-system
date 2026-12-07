using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.ViewModels
{
    public class ApprovisionnementViewModel
    {
        public int IdApprovisionnement { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime DateApprovisionnement { get; set; }
            = DateTime.Today;

        [Required]
        [Range(1, int.MaxValue,
            ErrorMessage = "Veuillez sélectionner un fournisseur.")]
        public int IdFournisseur { get; set; }

        [Required]
        [Range(1, int.MaxValue,
            ErrorMessage = "Veuillez sélectionner un utilisateur.")]
        public int IdUtilisateur { get; set; }

        public string Statut { get; set; } = "En attente";

        [MinLength(1,
            ErrorMessage = "Ajoutez au moins une ligne.")]
        public List<LigneApprovisionnementViewModel> Lignes
        { get; set; } = new();

        public decimal MontantTotal =>
            Lignes.Sum(l => l.SousTotal);
    }
}