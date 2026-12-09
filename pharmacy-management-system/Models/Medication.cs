using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pharmacy_management_system.Models
{
    public class Medicament
    {
        [Key]
        public int IdMedicament { get; set; }

        [Required]
        public string Nom { get; set; } = string.Empty;

        [Required]
        public string CodeBarres { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Indiquez un prix de vente positif ou nul.")]
        public decimal PrixVente { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Le seuil d’alerte ne peut pas être négatif.")]
        public int SeuilAlerte { get; set; }

        public int IdCategorie { get; set; }

        [ForeignKey(nameof(IdCategorie))]
        public Categorie Categorie { get; set; } = null!;

        public bool EstEnAlerte(int stockTotal)
        {
            return stockTotal <= SeuilAlerte;
        }
    }
}
