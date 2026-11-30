using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Warzywniak.Models;

[Table("vat_rates")]
public class VatRate
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [StringLength(50)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("rate")]
    public decimal Rate { get; set; }

    [Column("is_exempt")]
    public bool IsExempt { get; set; }

    public List<Product> Products { get; set; } = new();
}
