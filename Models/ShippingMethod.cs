using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Warzywniak.Models;

[Table("shipping_methods")]
public class ShippingMethod
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [StringLength(100)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("price", TypeName = "numeric(10,2)")]
    public decimal Price { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; }
}
