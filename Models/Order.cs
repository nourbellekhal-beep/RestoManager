
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RestoManager.Models.Enums;

namespace RestoManager.Models;

public class Order
{
    public int Id { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.Now;

    public OrderStatus Status { get; set; } = OrderStatus.New;

    public OrderType OrderType { get; set; } = OrderType.DineIn;

    [MaxLength(100)]
    public string? CustomerName { get; set; }

    public int? RestaurantTableId { get; set; }

    public string UserId { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Discount { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal TaxRate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TaxAmount { get; set; }

    [MaxLength(30)]
    public string? PromoCode { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public DateTime? ReadyAt { get; set; }

    public bool IsPaused { get; set; }

    public int RemainingSeconds { get; set; }

    public bool IsDelayed { get; set; }

    public RestaurantTable? Table { get; set; }

    public User? User { get; set; }

    public ICollection<OrderDetail> Details { get; set; } = new List<OrderDetail>();

    public Invoice? Invoice { get; set; }
}
