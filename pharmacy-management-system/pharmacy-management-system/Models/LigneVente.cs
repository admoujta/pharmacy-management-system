using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pharmacy_management_system.Models
{
    public class LigneVente
    {
        [Key]
        public int IdLigneVente { get; set; }

        [Range(1, int.MaxValue)]
        public int Quantite { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        public decimal PrixUnitaire { get; set; }

        public int IdVente { get; set; }

        [ForeignKey(nameof(IdVente))]
        public Vente Vente { get; set; } = null!;

        public int IdLot { get; set; }

        [ForeignKey(nameof(IdLot))]
        public Lot Lot { get; set; } = null!;

        public decimal CalculerSousTotal()
        {
            return Quantite * PrixUnitaire;
        }
    }
}