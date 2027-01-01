using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Warzywniak.Models;

[Table("currencies")]
public class Currency
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [StringLength(3)]
    [Column("code", TypeName = "character(3)")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("exchange_rate", TypeName = "numeric(14,6)")]
    public decimal ExchangeRate { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime UpdatedAt { get; set; }
}
