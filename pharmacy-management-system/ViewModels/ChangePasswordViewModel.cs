using System.ComponentModel.DataAnnotations;

namespace pharmacy_management_system.ViewModels
{
    public class ChangePasswordViewModel
    {
        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Mot de passe actuel")]
        public string CurrentPassword { get; set; }
            = string.Empty;

        [Required]
        [StringLength(128, MinimumLength = 12,
            ErrorMessage = "Le mot de passe doit contenir entre 12 et 128 caractères.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nouveau mot de passe")]
        public string NewPassword { get; set; }
            = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword),
            ErrorMessage = "Les mots de passe ne correspondent pas.")]
        [Display(Name = "Confirmer le mot de passe")]
        public string ConfirmPassword { get; set; }
            = string.Empty;
    }
}