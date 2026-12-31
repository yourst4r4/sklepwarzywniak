using System.ComponentModel.DataAnnotations;

namespace Warzywniak.ViewModels;

public class ProfileViewModel
{
    [Display(Name = "Wyświetlaj ceny netto")]
    public bool ShowNetPrices { get; set; }
}
