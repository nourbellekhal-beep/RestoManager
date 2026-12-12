using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace RestoManager.Models;

public static class AppRoles
{
    public const string Administrateur = "Administrateur";
    public const string Serveur = "Serveur";
    public const string Cuisinier = "Cuisinier";

    public static readonly string[] All = [Administrateur, Serveur, Cuisinier];
}

public class User : IdentityUser
{
    [Required(ErrorMessage = "Le nom complet est obligatoire.")]
    [StringLength(120, ErrorMessage = "Le nom complet ne peut pas dépasser 120 caractères.")]
    [Display(Name = "Nom complet")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le rôle est obligatoire.")]
    [StringLength(50)]
    [Display(Name = "Rôle")]
    public string Role { get; set; } = AppRoles.Serveur;

    [Display(Name = "Compte actif")]
    public bool IsActive { get; set; } = true;
}
