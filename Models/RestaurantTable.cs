using System.ComponentModel.DataAnnotations;

namespace RestoManager.Models;

public enum TableStatus
{
    Available,
    Occupied,
    Reserved
}

public class RestaurantTable
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le numéro de table est obligatoire.")]
    [Range(1, 9999, ErrorMessage = "Le numéro de table doit être supérieur à zéro.")]
    [Display(Name = "Numéro de table")]
    public int TableNumber { get; set; }

    [Required(ErrorMessage = "La capacité est obligatoire.")]
    [Range(1, 50, ErrorMessage = "La capacité doit être comprise entre 1 et 50 personnes.")]
    [Display(Name = "Capacité")]
    public int Capacity { get; set; }

    [Required(ErrorMessage = "Le statut est obligatoire.")]
    [Display(Name = "Statut")]
    public TableStatus Status { get; set; } = TableStatus.Available;
}
