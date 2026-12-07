using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.Models
{
    public class Fournisseur
    {
        [Key]
        public int IdFournisseur { get; set; }

        [Required]
        public string Nom { get; set; } = string.Empty;

        [Phone]
        public string Telephone { get; set; } = string.Empty;

        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        public string Adresse { get; set; } = string.Empty;
    }
}