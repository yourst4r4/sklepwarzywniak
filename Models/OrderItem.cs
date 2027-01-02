using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Warzywniak.Models;

[Table("order_items")]
public class OrderItem
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Column("order_id")]
    public long OrderId { get; set; }

    [Column("product_id")]
    public long? ProductId { get; set; }

    [Required]
    [StringLength(255)]
    [Column("product_name")]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(100)]
    [Column("product_symbol")]
    public string? ProductSymbol { get; set; }

    [Column("quantity")]
    public int Quantity { get; set; }
    
    [Required]
    [StringLength(20)]
    [Column("unit")]
    public string Unit { get; set; } = "szt.";

    [Column("unit_price_net", TypeName = "numeric(12,2)")]
    public decimal UnitPriceNet { get; set; }

    [Column("unit_price_gross", TypeName = "numeric(12,2)")]
    public decimal UnitPriceGross { get; set; }

    [Column("vat_rate", TypeName = "numeric(5,2)")]
    public decimal VatRate { get; set; }

    [Column("vat_exempt")]
    public bool VatExempt { get; set; }

    public Order? Order { get; set; }
}
