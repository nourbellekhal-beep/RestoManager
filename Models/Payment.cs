
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RestoManager.Models.Enums;

namespace RestoManager.Models;

public class Payment
{
    public int Id { get; set; }

    [Required]
    public int InvoiceId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0.01, 1000000)]
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }

    public PaymentStatus Status { get; set; }
        = PaymentStatus.Completed;

    public DateTime PaymentDate { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(18,2)")]
    public decimal? TenderedAmount { get; set; }

    public Invoice? Invoice { get; set; }
}
