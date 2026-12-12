
using System.ComponentModel.DataAnnotations;

namespace RestoManager.Models.ViewModels;

public class CreateOrderViewModel
{
    [Display(Name = "Utilisateur")]
    [Required]
    public int UserId { get; set; }

    [Display(Name = "Table")]
    public int? RestaurantTableId { get; set; }

    public List<OrderItemViewModel> Items { get; set; }
        = new();
}

public class OrderItemViewModel
{
    public int DishId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; } = 1;
}
