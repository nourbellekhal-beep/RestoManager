using System.ComponentModel.DataAnnotations;
using RestoManager.Models;

namespace RestoManager.ViewModels;

public class UserViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "Le nom complet est obligatoire.")]
    [StringLength(120, ErrorMessage = "Le nom complet ne peut pas dépasser 120 caractères.")]
    [Display(Name = "Nom complet")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Veuillez saisir une adresse e-mail valide.")]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères.")]
    [Display(Name = "Mot de passe")]
    public string? Password { get; set; }

    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Les deux mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le mot de passe")]
    public string? ConfirmPassword { get; set; }

    [Required(ErrorMessage = "Le rôle est obligatoire.")]
    [Display(Name = "Rôle")]
    public string Role { get; set; } = AppRoles.Serveur;

    [Display(Name = "Compte actif")]
    public bool IsActive { get; set; } = true;
}

public class UserIndexViewModel
{
    public IReadOnlyList<User> Users { get; set; } = [];
    public string? SearchTerm { get; set; }
    public string? SelectedRole { get; set; }
    public bool? SelectedStatus { get; set; }
    public int TotalCount { get; set; }
    public int ActiveCount { get; set; }
}
