using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.Models
{
    public class Client
    {
        [Key]
        public int IdClient { get; set; }

        [Required]
        public string Nom { get; set; } = string.Empty;

        [Required]
        public string Prenom { get; set; } = string.Empty;

        [Phone]
        public string Telephone { get; set; } = string.Empty;

        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}