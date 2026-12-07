using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pharmacy_management_system.Models
{
    public class Approvisionnement
    {
        [Key]
        public int IdApprovisionnement { get; set; }

        public DateTime DateApprovisionnement { get; set; }
            = DateTime.Now;

        [Required]
        public string Statut { get; set; } = "En attente";

        public int IdFournisseur { get; set; }

        [ForeignKey(nameof(IdFournisseur))]
        public Fournisseur Fournisseur { get; set; } = null!;

        public int IdUtilisateur { get; set; }

        [ForeignKey(nameof(IdUtilisateur))]
        public Utilisateur Utilisateur { get; set; } = null!;

        public ICollection<LigneApprovisionnement> Lignes { get; set; }
            = new List<LigneApprovisionnement>();

        public decimal CalculerTotal()
        {
            return Lignes.Sum(l => l.CalculerSousTotal());
        }

        public void Valider()
        {
            if (!Lignes.Any())
            {
                throw new InvalidOperationException(
                    "L'approvisionnement ne contient aucune ligne.");
            }

            Statut = "Valide";
        }
    }
}