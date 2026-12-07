using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pharmacy_management_system.Models
{
    public class Vente
    {
        [Key]
        public int IdVente { get; set; }

        public DateTime DateVente { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MontantTotal { get; set; }

        [Required]
        public string Statut { get; set; } = "En attente";

        public int IdUtilisateur { get; set; }

        [ForeignKey(nameof(IdUtilisateur))]
        public Utilisateur Utilisateur { get; set; } = null!;

        public int? IdClient { get; set; }

        [ForeignKey(nameof(IdClient))]
        public Client? Client { get; set; }

        public ICollection<LigneVente> Lignes { get; set; }
            = new List<LigneVente>();

        public decimal CalculerTotal()
        {
            return Lignes.Sum(l => l.CalculerSousTotal());
        }

        public void Valider()
        {
            if (!Lignes.Any())
            {
                throw new InvalidOperationException(
                    "La vente ne contient aucune ligne.");
            }

            MontantTotal = CalculerTotal();
            Statut = "Valide";
        }
    }
}