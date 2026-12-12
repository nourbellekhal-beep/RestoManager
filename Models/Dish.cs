using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestoManager.Models;

public class Dish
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
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Prix")]
    public decimal Price { get; set; }

    [StringLength(500)]
    [Display(Name = "Image")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Disponible")]
    public bool IsAvailable { get; set; } = true;

    [Display(Name = "Quantité en stock")]
    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; } = 12;

    [Required(ErrorMessage = "Une catégorie doit être sélectionnée.")]
    [Range(1, int.MaxValue, ErrorMessage = "Une catégorie doit être sélectionnée.")]
    [Display(Name = "Catégorie")]
    public int CategoryId { get; set; }

    public Category? Category { get; set; }
}
