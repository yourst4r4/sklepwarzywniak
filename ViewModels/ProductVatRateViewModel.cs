using System.ComponentModel.DataAnnotations;
using Warzywniak.Models;

namespace Warzywniak.ViewModels;

public class ProductVatRateViewModel
{
    public long ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Wybierz stawkę VAT.")]
    [Display(Name = "Stawka VAT")]
    public long VatRateId { get; set; }

    public List<VatRate> VatRates { get; set; } = new();
}
