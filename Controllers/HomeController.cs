using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Warzywniak.Data;
using Warzywniak.Models;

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
