using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Warzywniak.Data;
using Warzywniak.Models;
using Warzywniak.ViewModels;

namespace Warzywniak.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var visitCount = HttpContext.Session.GetInt32("VisitCount") ?? 0;
            visitCount++;

            HttpContext.Session.SetInt32("VisitCount", visitCount);
            ViewBag.VisitCount = visitCount;

            var products = await _context.Products
                .Where(product => product.IsVisible && product.DeletedAt == null)
                .ToListAsync();

            var bestSellingProducts = await (
                from item in _context.OrderItems
                join order in _context.Orders on item.OrderId equals order.Id
                join product in _context.Products on item.ProductId equals (long?)product.Id
                where order.Status != "Cancelled" &&
                      product.IsVisible &&
                      product.DeletedAt == null
                group item by new { product.Id, product.Name, product.ImageUrl } into sales
                orderby sales.Sum(item => item.Quantity) descending
                select new BestSellingProductViewModel
                {
                    ProductId = sales.Key.Id,
                    ProductName = sales.Key.Name,
                    ImageUrl = sales.Key.ImageUrl,
                    QuantitySold = sales.Sum(item => item.Quantity)
                })
                .Take(10)
                .ToListAsync();

            ViewBag.BestSellingProducts = bestSellingProducts;
            return View(products);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
