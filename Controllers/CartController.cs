using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http; 
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Warzywniak.Data;
using Warzywniak.Models;

namespace Warzywniak.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ApplicationDbContext _context;

    public CartController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(long productId)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdText, out var userId))
        {
            return Challenge();
        }

        var productExists = await _context.Products.AnyAsync(product =>
            product.Id == productId &&
            product.IsVisible &&
            product.DeletedAt == null);

        if (!productExists)
        {
            return NotFound();
        }

        var cart = await _context.Carts
            .Include(currentCart => currentCart.CartItems)
            .FirstOrDefaultAsync(currentCart => currentCart.UserId == userId);

        if (cart == null)
        {
            cart = new Cart
            {
                UserId = userId,
                CreatedAt = DateTime.SpecifyKind(
                    DateTime.Now,
                    DateTimeKind.Unspecified)
            };

            _context.Carts.Add(cart);
        }

        var item = cart.CartItems.FirstOrDefault(
            cartItem => cartItem.ProductId == productId);

        if (item == null)
        {
            cart.CartItems.Add(new CartItem
            {
                ProductId = productId,
                Quantity = 1
            });
        }
        else
        {
            item.Quantity++;
        }

        await _context.SaveChangesAsync();

        
        int totalItems = cart.CartItems.Sum(ci => ci.Quantity);
        HttpContext.Session.SetInt32("CartCount", totalItems);
        HttpContext.Session.SetString("LastAddedProductId", productId.ToString());
        

        return RedirectToAction(nameof(ShowCart));
    }

    [HttpGet]
    public async Task<IActionResult> ShowCart()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdText, out var userId))
        {
            return Challenge();
        }

        var items = await _context.CartItems
            .Include(cartItem => cartItem.Product)
                .ThenInclude(product => product.VatRate)
            .Where(cartItem => cartItem.Cart.UserId == userId)
            .ToListAsync();

        HttpContext.Session.SetInt32("CartCount", items.Sum(i => i.Quantity));

        return View(items);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Increase(long productId)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdText, out var userId))
            return Challenge();

        var item = await _context.CartItems
            .Include(ci => ci.Cart)
            .FirstOrDefaultAsync(ci =>
                ci.ProductId == productId &&
                ci.Cart.UserId == userId);

        if (item == null)
            return NotFound();

        item.Quantity++;

        await _context.SaveChangesAsync();

        await UpdateCartCount(userId);

        return RedirectToAction(nameof(ShowCart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decrease(long productId)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdText, out var userId))
            return Challenge();

        var item = await _context.CartItems
            .Include(ci => ci.Cart)
            .FirstOrDefaultAsync(ci =>
                ci.ProductId == productId &&
                ci.Cart.UserId == userId);

        if (item == null)
            return NotFound();

        if (item.Quantity > 1)
        {
            item.Quantity--;
        }
        else
        {
            _context.CartItems.Remove(item);
        }

        await _context.SaveChangesAsync();

        await UpdateCartCount(userId);

        return RedirectToAction(nameof(ShowCart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(long productId)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdText, out var userId))
            return Challenge();

        var item = await _context.CartItems
            .Include(ci => ci.Cart)
            .FirstOrDefaultAsync(ci =>
                ci.ProductId == productId &&
                ci.Cart.UserId == userId);

        if (item == null)
            return NotFound();

        _context.CartItems.Remove(item);

        await _context.SaveChangesAsync();

        await UpdateCartCount(userId);

        return RedirectToAction(nameof(ShowCart));
    }

    // Aktualizacja liczby produktów w sesji
    private async Task UpdateCartCount(long userId)
    {
        var totalItems = await _context.CartItems
            .Where(ci => ci.Cart.UserId == userId)
            .SumAsync(ci => (int?)ci.Quantity) ?? 0;

        HttpContext.Session.SetInt32("CartCount", totalItems);
    }

}
