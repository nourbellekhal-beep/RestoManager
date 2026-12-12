using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestoManager.Models;

public class PromoCode
{
    public int Id { get; set; }

    [Required]
    [MaxLength(30)]
    public string Code { get; set; } = string.Empty;

    [Column(TypeName = "decimal(5,2)")]
    public decimal Percent { get; set; }

    public bool IsActive { get; set; } = true;
}
