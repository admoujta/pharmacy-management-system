using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace pharmacy_management_system.ViewModels
{
    public class VenteViewModel
    {
        public int IdVente { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime DateVente { get; set; }
            = DateTime.Today;

        [BindNever]
        public int IdUtilisateur { get; set; }

        public int? IdClient { get; set; }

        [Required]
        [MinLength(1,
            ErrorMessage = "Ajoutez au moins un article.")]
        public List<LigneVenteViewModel> Lignes
        { get; set; } = new();
    }
}