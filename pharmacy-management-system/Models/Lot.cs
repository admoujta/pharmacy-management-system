using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace pharmacy_management_system.Models
{
    public class Lot
    {
        [Key]
        public int IdLot { get; set; }

        [Required]
        public string NumeroLot { get; set; } = string.Empty;

        public DateTime DatePeremption { get; set; }

        [Range(0, int.MaxValue)]
        [BindNever]
        public int QuantiteStock { get; set; }

        public int IdMedicament { get; set; }

        [ForeignKey(nameof(IdMedicament))]
        public Medicament Medicament { get; set; } = null!;

        public bool EstPerime()
        {
            return DatePeremption.Date < DateTime.Today;
        }

        public bool EstDisponible(int quantite)
        {
            return quantite > 0 &&
                   QuantiteStock >= quantite &&
                   !EstPerime();
        }
    }
}
