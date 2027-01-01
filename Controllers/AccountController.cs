using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Warzywniak.Data;
using Warzywniak.Models;
using Warzywniak.ViewModels;
using Microsoft.AspNetCore.Http;

namespace Warzywniak.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AccountController(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }
  
    // REJESTRACJA

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(User user, string password, string confirmPassword)
    {
        ModelState.Remove(nameof(user.PasswordHash));
        ModelState.Remove(nameof(user.Role));

        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            ModelState.AddModelError("", "Hasło musi mieć co najmniej 6 znaków.");
        }

        if (password != confirmPassword)
        {
            ModelState.AddModelError("", "Hasła nie są zgodne.");
        }

        bool userExists = await _context.Users.AnyAsync(u =>
            u.Login == user.Login || u.Email == user.Email);

        if (userExists)
        {
            ModelState.AddModelError("", "Login lub adres e-mail jest już zajęty.");
        }

        if (!ModelState.IsValid)
        {
            return View(user);
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, password);
        user.Role = "Customer";
        user.ShowNetPrices = false;
        user.NewsletterEnabled = false;
        user.ProductsPerPage = 12;
        user.CreatedAt = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Login));
    }

    // LOGOWANIE

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            ModelState.AddModelError("", "Podaj login lub e-mail oraz hasło.");
            return View();
        }

        var user = await _context.Users.FirstOrDefaultAsync(u =>
            u.Login == login || u.Email == login);

        if (user == null)
        {
            ModelState.AddModelError("", "Nieprawidłowy login lub hasło.");
            return View();
        }

        var result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            password);

        if (result == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Nieprawidłowy login lub hasło.");
            return View();
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Login),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        HttpContext.Session.SetString("UserId", user.Id.ToString());
        HttpContext.Session.SetString("UserLogin", user.Login);
        HttpContext.Session.SetString("UserRole", user.Role);
        HttpContext.Session.SetString("ShowNetPrices", user.ShowNetPrices.ToString());
        HttpContext.Session.SetString("ProductsPerPage", user.ProductsPerPage.ToString());


        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(userIdText, out var userId))
        {
            return Challenge();
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return NotFound();
        }

        return View(new ProfileViewModel { ShowNetPrices = user.ShowNetPrices });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(userIdText, out var userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            return NotFound();
        }

        user.ShowNetPrices = model.ShowNetPrices;
        await _context.SaveChangesAsync();
        HttpContext.Session.SetString("ShowNetPrices", user.ShowNetPrices.ToString());

        TempData["ProfileSaved"] = "Ustawienia profilu zostały zapisane.";
        return RedirectToAction(nameof(Profile));
    }

    // WYLOGOWANIE

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        HttpContext.Session.Clear();

        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied()
    {
        return View();
    }
}
