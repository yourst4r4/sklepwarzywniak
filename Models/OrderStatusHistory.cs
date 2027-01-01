using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Warzywniak.Models;

[Table("order_status_history")]
public class OrderStatusHistory
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Column("order_id")]
    public long OrderId { get; set; }

    [StringLength(30)]
    [Column("old_status")]
    public string? OldStatus { get; set; }

    [Required]
    [StringLength(30)]
    [Column("new_status")]
    public string NewStatus { get; set; } = string.Empty;

    [Column("changed_at", TypeName = "timestamp without time zone")]
    public DateTime ChangedAt { get; set; }

    [Column("changed_by")]
    public long? ChangedBy { get; set; }
}
