namespace Warzywniak.ViewModels;

public class BestSellingProductViewModel
{
    public long ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int QuantitySold { get; set; }
}
