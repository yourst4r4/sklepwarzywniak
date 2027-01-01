using System.ComponentModel.DataAnnotations;
using Warzywniak.Models;

namespace Warzywniak.ViewModels;

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Podaj adres dostawy.")]
    [Display(Name = "Adres dostawy")]
    public string ShippingAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Wybierz sposób płatności.")]
    [Display(Name = "Sposób płatności")]
    public long? PaymentMethodId { get; set; }

    [Required(ErrorMessage = "Wybierz sposób dostawy.")]
    [Display(Name = "Sposób dostawy")]
    public long? ShippingMethodId { get; set; }

    public List<PaymentMethod> PaymentMethods { get; set; } = new();
    public List<ShippingMethod> ShippingMethods { get; set; } = new();
    public List<CartItem> CartItems { get; set; } = new();
    public decimal TotalNet { get; set; }
    public decimal TotalGross { get; set; }
    public decimal ShippingPrice { get; set; }
}
