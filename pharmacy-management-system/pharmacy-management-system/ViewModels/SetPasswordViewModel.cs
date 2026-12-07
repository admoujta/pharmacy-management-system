using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace pharmacy_management_system.ViewModels
{
    public class SetPasswordViewModel
    {
        public int IdUtilisateur { get; set; }

        [BindNever]
        public string NomComplet { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [StringLength(128, MinimumLength = 12,
            ErrorMessage = "Le mot de passe doit contenir entre 12 et 128 caractères.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nouveau mot de passe")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirmez le mot de passe.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password),
            ErrorMessage = "Les mots de passe ne correspondent pas.")]
        [Display(Name = "Confirmer le mot de passe")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}