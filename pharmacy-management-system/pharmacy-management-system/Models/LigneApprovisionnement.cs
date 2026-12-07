using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pharmacy_management_system.Models
{
    public class LigneApprovisionnement
    {
        [Key]
        public int IdLigneAppro { get; set; }

        [Range(1, int.MaxValue)]
        public int Quantite { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        public decimal PrixAchat { get; set; }

        public int IdApprovisionnement { get; set; }

        [ForeignKey(nameof(IdApprovisionnement))]
        public Approvisionnement Approvisionnement { get; set; } = null!;

        public int IdLot { get; set; }

        [ForeignKey(nameof(IdLot))]
        public Lot Lot { get; set; } = null!;

        public decimal CalculerSousTotal()
        {
            return Quantite * PrixAchat;
        }
    }
}