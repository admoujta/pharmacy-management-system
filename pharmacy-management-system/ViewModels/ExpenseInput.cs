using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.ViewModels;

public sealed class ExpenseInput
{
    [Required, StringLength(150)] public string Libelle { get; set; } = "";
    [Required, StringLength(50)] public string Categorie { get; set; } = "";
    [Range(typeof(decimal), "0.01", "9999999999999999.99")] public decimal Montant { get; set; }
    [DataType(DataType.Date)] public DateTime Date { get; set; } = DateTime.Today;
}
