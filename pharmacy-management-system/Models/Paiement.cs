using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pharmacy_management_system.Models
{
    public class Paiement
    {
        [Key]
        public int IdPaiement { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, double.MaxValue)]
        public decimal Montant { get; set; }

        [Required]
        public string ModePaiement { get; set; } = string.Empty;

        public DateTime DatePaiement { get; set; } = DateTime.Now;

        public int IdVente { get; set; }

        [ForeignKey(nameof(IdVente))]
        public Vente Vente { get; set; } = null!;
    }
}