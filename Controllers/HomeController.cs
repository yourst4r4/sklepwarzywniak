using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Warzywniak.Models;

namespace Warzywniak.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            var visitCount = HttpContext.Session.GetInt32("VisitCount") ?? 0;
            visitCount++;

            HttpContext.Session.SetInt32("VisitCount", visitCount);
            ViewBag.VisitCount = visitCount;

            return View();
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
