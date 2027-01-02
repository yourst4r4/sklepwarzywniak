using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Warzywniak.Data;
using Warzywniak.Models;
using Warzywniak.ViewModels;

namespace Warzywniak.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private static readonly string[] OrderStatuses =
    {
        "New", "Processing", "Completed", "Cancelled"
    };

    private readonly ApplicationDbContext _context;

    public OrdersController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        if (!TryGetUserId(out var userId))
        {
            return Challenge();
        }

        var model = await CreateCheckoutModelAsync(userId);
        if (model.CartItems.Count == 0)
        {
            TempData["CheckoutError"] = "Koszyk jest pusty.";
            return RedirectToAction("ShowCart", "Cart");
        }

        if (model.CartItems.Any(item => item.Product?.VatRate == null))
        {
            TempData["CheckoutError"] = "Nie można złożyć zamówienia: produkt w koszyku nie ma przypisanej stawki VAT.";
            return RedirectToAction("ShowCart", "Cart");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        if (!TryGetUserId(out var userId))
        {
            return Challenge();
        }

        var cartItems = await GetCartItemsAsync(userId);
        model.CartItems = cartItems;
        model.PaymentMethods = await _context.PaymentMethods
            .Where(method => method.IsActive)
            .OrderBy(method => method.Name)
            .ToListAsync();
        model.ShippingMethods = await _context.ShippingMethods
            .Where(method => method.IsActive)
            .OrderBy(method => method.Name)
            .ToListAsync();

        if (cartItems.Count == 0)
        {
            TempData["CheckoutError"] = "Koszyk jest pusty.";
            return RedirectToAction("ShowCart", "Cart");
        }

        if (cartItems.Any(item => item.Product?.VatRate == null))
        {
            TempData["CheckoutError"] = "Nie można złożyć zamówienia: produkt w koszyku nie ma przypisanej stawki VAT.";
            return RedirectToAction("ShowCart", "Cart");
        }

        SetTotals(model);

        var paymentMethod = model.PaymentMethodId.HasValue
            ? await _context.PaymentMethods.FirstOrDefaultAsync(method =>
                method.Id == model.PaymentMethodId && method.IsActive)
            : null;
        if (paymentMethod == null)
        {
            ModelState.AddModelError(nameof(model.PaymentMethodId), "Wybierz aktywny sposób płatności.");
        }

        var shippingMethod = model.ShippingMethodId.HasValue
            ? await _context.ShippingMethods.FirstOrDefaultAsync(method =>
                method.Id == model.ShippingMethodId && method.IsActive)
            : null;
        if (shippingMethod == null)
        {
            ModelState.AddModelError(nameof(model.ShippingMethodId), "Wybierz aktywny sposób dostawy.");
        }

        var currency = (await _context.Currencies.ToListAsync())
            .FirstOrDefault(item => item.Code.Trim() == "PLN");
        if (currency == null)
        {
            ModelState.AddModelError(string.Empty, "W bazie nie znaleziono waluty PLN. Nie można utworzyć zamówienia.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var goodsNet = cartItems.Sum(GetNetPriceForQuantity);        
        var goodsGross = cartItems.Sum(item =>
        {
            var product = item.Product!;
            var netPrice = GetNetPriceForQuantity(item);

            return Math.Round(
                netPrice * (1m + product.VatRate!.Rate / 100m),
                2,
                MidpointRounding.AwayFromZero);
        });

        var order = new Order
        {
            UserId = userId,
            OrderNumber = $"ORD-{Guid.NewGuid():N}",
            Status = "New",
            PaymentMethodId = paymentMethod!.Id,
            ShippingMethodId = shippingMethod!.Id,
            ShippingAddress = model.ShippingAddress.Trim(),
            CurrencyId = currency!.Id,
            TotalNet = Math.Round(goodsNet, 2, MidpointRounding.AwayFromZero),
            TotalGross = Math.Round(goodsGross + shippingMethod.Price, 2, MidpointRounding.AwayFromZero),
            CreatedAt = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified),
            Items = cartItems.Select(item =>
            {
                var product = item.Product!;
                var vatRate = product.VatRate!;
                var unitGross = Math.Round(
                    product.PriceNet * (1m + vatRate.Rate / 100m),
                    2,
                    MidpointRounding.AwayFromZero);

                var selectedNetPrice = GetNetPriceForQuantity(item);

                var selectedGrossPrice = Math.Round(
                    selectedNetPrice * (1m + vatRate.Rate / 100m),
                    2,
                    MidpointRounding.AwayFromZero);

                return new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ProductSymbol = product.Symbol,
                    Quantity = 1,
                    Unit = GetSelectedUnit(item),
                    UnitPriceNet = selectedNetPrice,
                    UnitPriceGross = selectedGrossPrice,
                    VatRate = vatRate.Rate,
                    VatExempt = vatRate.IsExempt
                };
            }).ToList()
        };

        await using var transaction = await _context.Database.BeginTransactionAsync();
        _context.Orders.Add(order);
        _context.CartItems.RemoveRange(cartItems);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        HttpContext.Session.SetInt32("CartCount", 0);

        return RedirectToAction(nameof(Confirmation), new { id = order.Id });
    }

    [HttpGet]
    public async Task<IActionResult> History()
    {
        if (!TryGetUserId(out var userId))
        {
            return Challenge();
        }

        var orders = await _context.Orders
            .Include(order => order.Items)
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync();

        return View(orders);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(long orderId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Challenge();
        }

        var order = await _context.Orders
            .FirstOrDefaultAsync(item => item.Id == orderId && item.UserId == userId);

        if (order == null)
        {
            return NotFound();
        }

        if (order.Status != "New")
        {
            TempData["OrderCancellationError"] =
                "Można anulować tylko zamówienie ze statusem „nowe”. W razie potrzeby skontaktuj się ze sklepem.";
            return RedirectToAction(nameof(History));
        }

        _context.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = order.Status,
            NewStatus = "Cancelled",
            ChangedAt = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified),
            ChangedBy = userId
        });

        order.Status = "Cancelled";
        await _context.SaveChangesAsync();

        TempData["OrderCancelled"] = "Zamówienie zostało anulowane.";
        return RedirectToAction(nameof(History));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Manage()
    {
        var orders = await _context.Orders
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync();

        return View(orders);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(long orderId, string status)
    {
        if (!OrderStatuses.Contains(status))
        {
            return BadRequest("Nieprawidłowy status zamówienia.");
        }

        var order = await _context.Orders
            .FirstOrDefaultAsync(item => item.Id == orderId);
        if (order == null)
        {
            return NotFound();
        }

        if (order.Status != status)
        {
            if (!TryGetUserId(out var adminId))
            {
                return Challenge();
            }

            _context.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                OldStatus = order.Status,
                NewStatus = status,
                ChangedAt = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified),
                ChangedBy = adminId
            });

            order.Status = status;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
                when (exception.GetBaseException() is PostgresException postgresException &&
                      IsInventoryShortage(postgresException))
            {
                TempData["OrderStatusError"] =
                    "Nie można zrealizować zamówienia — brakuje produktu w magazynie. Zamówienie zachowało poprzedni status.";
                return RedirectToAction(nameof(Manage));
            }
        }

        TempData["OrderStatusSaved"] = "Status zamówienia został zapisany.";
        return RedirectToAction(nameof(Manage));
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(long id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Challenge();
        }

        var order = await _context.Orders
            .Include(item => item.Items)
            .Include(item => item.PaymentMethod)
            .Include(item => item.ShippingMethod)
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == userId);

        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }

    private async Task<CheckoutViewModel> CreateCheckoutModelAsync(long userId)
    {
        var cartItems = await GetCartItemsAsync(userId);
        var model = new CheckoutViewModel
        {
            CartItems = cartItems,
            PaymentMethods = await _context.PaymentMethods
                .Where(method => method.IsActive)
                .OrderBy(method => method.Name)
                .ToListAsync(),
            ShippingMethods = await _context.ShippingMethods
                .Where(method => method.IsActive)
                .OrderBy(method => method.Name)
                .ToListAsync()
        };

        model.PaymentMethodId = model.PaymentMethods.FirstOrDefault()?.Id;
        model.ShippingMethodId = model.ShippingMethods.FirstOrDefault()?.Id;
        SetTotals(model);
        return model;
    }
    
    private static void SetTotals(CheckoutViewModel model)
    {
        model.TotalNet = Math.Round(
            model.CartItems.Sum(GetNetPriceForQuantity),
            2,
            MidpointRounding.AwayFromZero);

        var goodsGross = model.CartItems.Sum(item =>
        {
            var product = item.Product!;
            var netPrice = GetNetPriceForQuantity(item);

            return Math.Round(
                netPrice * (1m + product.VatRate!.Rate / 100m),
                2,
                MidpointRounding.AwayFromZero);
        });

        model.ShippingPrice = model.ShippingMethods
            .FirstOrDefault(method => method.Id == model.ShippingMethodId)?.Price ?? 0m;

        model.TotalGross = Math.Round(
            goodsGross + model.ShippingPrice,
            2,
            MidpointRounding.AwayFromZero);
    }

    private static bool IsWeightProduct(Product product)
    {
        return product.Unit.Trim().ToLowerInvariant() != "szt.";
    }

    private static decimal GetUnitGrams(Product product)
    {
        var unit = product.Unit.Trim().ToLowerInvariant();

        if (unit.Contains("kg"))
            return 1000m;

        if (unit.Contains("500"))
            return 500m;

        if (unit.Contains("250"))
            return 250m;

        if (unit.Contains("125"))
            return 125m;

        if (unit.Contains("100"))
            return 100m;

        throw new InvalidOperationException(
            $"Nieobsługiwana jednostka produktu: {product.Unit}");
    }

    private static decimal GetNetPriceForQuantity(CartItem item)
    {
        var product = item.Product!;

        if (!IsWeightProduct(product))
            return product.PriceNet * item.Quantity;

        var grams = GetUnitGrams(product);
        var pricePer100g = product.PriceNet * 100m / grams;

        return pricePer100g * item.Quantity;
    }

    private static string GetSelectedUnit(CartItem item)
    {
        return IsWeightProduct(item.Product!)
            ? $"{item.Quantity * 100} g"
            : $"{item.Quantity} szt.";
    }

    private async Task<List<CartItem>> GetCartItemsAsync(long userId)
    {
        return await _context.CartItems
            .Include(item => item.Product)
                .ThenInclude(product => product!.VatRate)
            .Where(item => item.Cart.UserId == userId)
            .ToListAsync();
    }

    private static bool IsInventoryShortage(PostgresException exception)
    {
        return exception.SqlState == "P0001" &&
               (exception.MessageText.Contains("ilosci produktu", StringComparison.OrdinalIgnoreCase) ||
                exception.MessageText.Contains("ilości produktu", StringComparison.OrdinalIgnoreCase));
    }

    private bool TryGetUserId(out long userId)
    {
        return long.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out userId);
    }
}
