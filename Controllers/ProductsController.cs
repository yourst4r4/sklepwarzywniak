
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Warzywniak.Data;
using Warzywniak.Models;
using Warzywniak.ViewModels;

namespace Warzywniak.Controllers;

public class ProductsController : Controller
{
    private static readonly (decimal Rate, bool IsExempt, string Name)[] LegalVatRates =
    {
        (23m, false, "Stawka podstawowa"),
        (8m, false, "Stawka obniżona"),
        (5m, false, "Stawka obniżona"),
        (0m, false, "Stawka zerowa"),
        (0m, true, "Zwolnienie z VAT")
    };

    private readonly ApplicationDbContext _context;

    public ProductsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Strona główna kategorii produktów
    public async Task<IActionResult> List()
    {
        var categories = await _context.Categories
            .Where(category => category.IsVisible)
            .OrderBy(category => category.Name)
            .ToListAsync();

        return View(categories);
    }

    // Proste wyszukiwanie po nazwie, symbolu i opisie
    // Operatory: AND (oba słowa), OR (jedno z słów), NOT (bez słowa)
    public async Task<IActionResult> Search(string search)
    {
        var products = await _context.Products
            .Include(product => product.VatRate)
            .Where(product => product.IsVisible && product.DeletedAt == null)
            .OrderBy(product => product.Name)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchWords = search
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            var result = new List<Product>();

            foreach (var product in products)
            {
                var name = product.Name ?? "";
                var symbol = product.Symbol ?? "";
                var description = product.Description ?? "";

                bool finalResult = false;
                bool groupResult = true;

                for (int i = 0; i < searchWords.Length; i++)
                {
                    var word = searchWords[i];

                    if (word.Equals("AND", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (word.Equals("OR", StringComparison.OrdinalIgnoreCase))
                    {
                        finalResult = finalResult || groupResult;
                        groupResult = true;
                        continue;
                    }

                    bool excludeWord = word.Equals("NOT", StringComparison.OrdinalIgnoreCase);

                    if (excludeWord)
                    {
                        i++;

                        if (i >= searchWords.Length)
                        {
                            break;
                        }

                        word = searchWords[i];
                    }

                    bool found = name.Contains(word, StringComparison.OrdinalIgnoreCase) ||
                                 symbol.Contains(word, StringComparison.OrdinalIgnoreCase) ||
                                 description.Contains(word, StringComparison.OrdinalIgnoreCase);

                    if (excludeWord)
                    {
                        groupResult = groupResult && !found;
                    }
                    else
                    {
                        groupResult = groupResult && found;
                    }
                }

                finalResult = finalResult || groupResult;

                if (finalResult)
                {
                    result.Add(product);
                }
            }

            products = result;
        }

        ViewBag.CategoryName = string.IsNullOrWhiteSpace(search)
            ? "Wszystkie produkty"
            : $"Wyniki wyszukiwania: {search.Trim()}";
        ViewBag.SearchText = search?.Trim();
        ViewBag.ShowNetPrices =
            HttpContext.Session.GetString("ShowNetPrices") == bool.TrueString;

        return View("Category", products);
    }

    // Produkty należące do wybranej kategorii
    public async Task<IActionResult> Category(long id)
    {
        var category = await _context.Categories
            .Include(category => category.Products)
                .ThenInclude(product => product.VatRate)
            .FirstOrDefaultAsync(category =>
                category.Id == id && category.IsVisible);

        if (category == null)
        {
            return NotFound();
        }

        var products = category.Products
            .Where(product => product.IsVisible && product.DeletedAt == null)
            .OrderBy(product => product.Name)
            .ToList();

        ViewBag.CategoryName = category.Name;
        ViewBag.ShowNetPrices =
            HttpContext.Session.GetString("ShowNetPrices") == bool.TrueString;

        return View(products);
    }

    // Edycja VAT - tylko administrator
    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> EditVatRate(long id)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(product =>
                product.Id == id && product.DeletedAt == null);

        if (product == null)
        {
            return NotFound();
        }

        var model = new ProductVatRateViewModel
        {
            ProductId = product.Id,
            ProductName = product.Name,
            VatRateId = product.VatRateId,
            VatRates = await GetLegalVatRatesAsync()
        };

        return View(model);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditVatRate(ProductVatRateViewModel model)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(product =>
                product.Id == model.ProductId && product.DeletedAt == null);

        if (product == null)
        {
            return NotFound();
        }

        var selectedRate = await _context.VatRates.FindAsync(model.VatRateId);

        if (selectedRate == null || !LegalVatRates.Any(legalRate =>
                legalRate.Rate == selectedRate.Rate &&
                legalRate.IsExempt == selectedRate.IsExempt))
        {
            ModelState.AddModelError(
                nameof(model.VatRateId),
                "Wybierz stawkę z listy obowiązujących stawek VAT.");
        }

        if (!ModelState.IsValid)
        {
            model.ProductId = product.Id;
            model.ProductName = product.Name;
            model.VatRates = await GetLegalVatRatesAsync();

            return View(model);
        }

        product.VatRateId = selectedRate!.Id;

        await _context.SaveChangesAsync();

        TempData["VatRateSaved"] =
            "Stawka VAT produktu została zapisana.";

        return RedirectToAction(nameof(List));
    }

    private async Task<List<VatRate>> GetLegalVatRatesAsync()
    {
        var rates = await _context.VatRates.ToListAsync();

        foreach (var legalRate in LegalVatRates)
        {
            var existingRate = rates.FirstOrDefault(rate =>
                rate.Rate == legalRate.Rate &&
                rate.IsExempt == legalRate.IsExempt);

            if (existingRate == null)
            {
                existingRate = new VatRate
                {
                    Rate = legalRate.Rate,
                    IsExempt = legalRate.IsExempt,
                    Name = legalRate.Name
                };

                _context.VatRates.Add(existingRate);
                rates.Add(existingRate);
            }
            else
            {
                existingRate.Name = legalRate.Name;
            }
        }

        await _context.SaveChangesAsync();

        return rates
            .Where(rate => LegalVatRates.Any(legalRate =>
                legalRate.Rate == rate.Rate &&
                legalRate.IsExempt == rate.IsExempt))
            .OrderBy(rate => rate.IsExempt)
            .ThenByDescending(rate => rate.Rate)
            .ToList();
    }

    // Szczegóły produktu
    public async Task<IActionResult> Details(long id)
    {
        var product = await _context.Products
            .Include(product => product.VatRate)
            .FirstOrDefaultAsync(product =>
                product.Id == id &&
                product.IsVisible &&
                product.DeletedAt == null);

        if (product == null)
        {
            return NotFound();
        }

        return View(product);
    }
}
