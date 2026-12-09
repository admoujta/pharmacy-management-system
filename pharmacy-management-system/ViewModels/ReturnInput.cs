using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.ViewModels;

public sealed class ReturnInput
{
    [Range(1, int.MaxValue)] public int Vente { get; set; }
    [Range(1, int.MaxValue)] public int Ligne { get; set; }
    [Range(1, int.MaxValue)] public int Quantite { get; set; } = 1;
    [Required, StringLength(250)] public string Motif { get; set; } = "";
    [StringLength(20)] public string? Mode { get; set; }
}
