using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Warzywniak.Models;

[Table("products")]
public class Product
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [StringLength(255)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    [Column("symbol")]
    public string? Symbol { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    [Column("image_url")]
    public string? ImageUrl { get; set; }

	[Column("image_url2")]
	public string? ImageUrl2 { get; set; }

    [Column("price_net")]
    public decimal PriceNet { get; set; }

	[StringLength(20)]
	[Column("unit")]
	public string Unit { get; set; } = "1 kg";

    [Column("vat_rate_id")]
    public long VatRateId { get; set; }

    [Column("category_id")]
    public long CategoryId { get; set; }

    [Column("manufacturer_id")]
    public long? ManufacturerId { get; set; }

    [StringLength(255)]
    [Column("expert_email")]
    public string? ExpertEmail { get; set; }

    [Column("is_visible")]
    public bool IsVisible { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime CreatedAt { get; set; }

    [Column("deleted_at", TypeName = "timestamp without time zone")]
    public DateTime? DeletedAt { get; set; }

    public Category? Category { get; set; }
    public VatRate? VatRate { get; set; }
    public List<CartItem> CartItems { get; set; } = new();
}
