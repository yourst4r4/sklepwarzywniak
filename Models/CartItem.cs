using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Warzywniak.Models;

[Table("cart_items")]
public class CartItem
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Column("cart_id")]
    public long CartId { get; set; }

    [Column("product_id")]
    public long ProductId { get; set; }

    [Column("quantity")]
    public int Quantity { get; set; } = 1;

    public Cart? Cart { get; set; }
    public Product? Product { get; set; }
}
