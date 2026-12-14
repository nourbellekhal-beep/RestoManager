
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestoManager.Models;

public class OrderDetail
{
    public int Id { get; set; }

    [Required]
    public int OrderId { get; set; }

    [Required]
    public int DishId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }

    [MaxLength(250)]
    public string? Notes { get; set; }

    [NotMapped]
    public decimal SubTotal => Quantity * UnitPrice;

    public Order? Order { get; set; }

    public Dish? Dish { get; set; }
}
