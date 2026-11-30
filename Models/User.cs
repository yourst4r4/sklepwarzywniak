using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Warzywniak.Models;

[Table("users")]
public class User
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required(ErrorMessage = "Podaj login")]
    [StringLength(100)]
    [Display(Name = "Login")]
    [Column("login")]
    public string Login { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj adres e-mail")]
    [EmailAddress(ErrorMessage = "Niepoprawny adres e-mail")]
    [StringLength(255)]
    [Display(Name = "Adres e-mail")]
    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Column("password_hash")]
    public string PasswordHash { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj imię")]
    [StringLength(100)]
    [Display(Name = "Imię")]
    [Column("first_name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj nazwisko")]
    [StringLength(100)]
    [Display(Name = "Nazwisko")]
    [Column("last_name")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Telefon")]
    [Column("phone")]
    public string? Phone { get; set; }

    [StringLength(20)]
    [Column("role")]
    public string Role { get; set; } = "Customer";

    [Column("show_net_prices")]
    public bool ShowNetPrices { get; set; }

    [Column("newsletter_enabled")]
    public bool NewsletterEnabled { get; set; }

    [Column("products_per_page")]
    public int ProductsPerPage { get; set; } = 12;

    [Column("preferred_currency_id")]
    public long? PreferredCurrencyId { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime CreatedAt { get; set; } = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

    public Cart? Cart { get; set; }
}
