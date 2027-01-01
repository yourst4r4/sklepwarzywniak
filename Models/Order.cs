using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Warzywniak.Models;

[Table("orders")]
public class Order
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Column("user_id")]
    public long UserId { get; set; }

    [Required]
    [StringLength(50)]
    [Column("order_number")]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "New";

    [Column("payment_method_id")]
    public long? PaymentMethodId { get; set; }

    [Column("shipping_method_id")]
    public long? ShippingMethodId { get; set; }

    [Required]
    [Column("shipping_address")]
    public string ShippingAddress { get; set; } = string.Empty;

    [Column("currency_id")]
    public long CurrencyId { get; set; }

    [Column("total_net", TypeName = "numeric(12,2)")]
    public decimal TotalNet { get; set; }

    [Column("total_gross", TypeName = "numeric(12,2)")]
    public decimal TotalGross { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime CreatedAt { get; set; }

    public PaymentMethod? PaymentMethod { get; set; }
    public ShippingMethod? ShippingMethod { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}
