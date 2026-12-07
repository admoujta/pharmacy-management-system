using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.Models
{
    public class Role
    {
        [Key]
        public int IdRole { get; set; }

        [Required]
        public string NomRole { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;
    }
}