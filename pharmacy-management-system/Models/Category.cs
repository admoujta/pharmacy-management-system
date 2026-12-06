using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.Models
{
    public class Categorie
    {
        [Key]
        public int IdCategorie { get; set; }

        [Required]
        [StringLength(100)]
        public string Libelle { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;
    }
}