using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using RestoManager.Models;

namespace RestoManager.ViewModels;

public class DishFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du plat est obligatoire.")]
    [StringLength(150, ErrorMessage = "Le nom du plat ne peut pas dépasser 150 caractères.")]
    [Display(Name = "Nom du plat")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "La description ne peut pas dépasser 1000 caractères.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Le prix est obligatoire.")]
    [Range(0.01, 999999.99, ErrorMessage = "Le prix doit être strictement supérieur à zéro.")]
    [Display(Name = "Prix (DH)")]
    public decimal Price { get; set; }

    [StringLength(500)]
    [Display(Name = "URL de l'image (optionnel)")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Téléverser une image")]
    public IFormFile? ImageFile { get; set; }

    [Display(Name = "Disponible pour les commandes")]
    public bool IsAvailable { get; set; } = true;

    [Required(ErrorMessage = "Une catégorie doit être sélectionnée.")]
    [Range(1, int.MaxValue, ErrorMessage = "Une catégorie doit être sélectionnée.")]
    [Display(Name = "Catégorie")]
    public int CategoryId { get; set; }

    public IReadOnlyList<Category> Categories { get; set; } = [];
}

public class DishIndexViewModel
{
    public IReadOnlyList<Dish> Dishes { get; set; } = [];
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public string? SearchTerm { get; set; }
    public int? SelectedCategoryId { get; set; }
    public bool? SelectedAvailability { get; set; }
    public string SortBy { get; set; } = "name_asc";
}
