using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace pharmacy_management_system.Models
{
    public class Utilisateur
    {
        [Key]
        public int IdUtilisateur { get; set; }

        [Required]
        public string Nom { get; set; } = string.Empty;

        [Required]
        public string Prenom { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        public string Telephone { get; set; } = string.Empty;

        [JsonIgnore]
        [ScaffoldColumn(false)]
        public string? PasswordHash { get; set; }

        [Required]
        [StringLength(64)]
        public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

        public bool DoitChangerMotDePasse { get; set; }

        [Required]
        public string Statut { get; set; } = "Actif";

        public int IdRole { get; set; }

        [ForeignKey(nameof(IdRole))]
        public Role Role { get; set; } = null!;

        public bool EstActif()
        {
            return Statut == "Actif";
        }

        public void InvaliderSessions()
        {
            SecurityStamp = Guid.NewGuid().ToString("N");
        }

    }
}
