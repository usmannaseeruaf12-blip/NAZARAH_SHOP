using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NAZARAH_SHOP.Data;
using NAZARAH_SHOP.Helpers;
using NAZARAH_SHOP.Models;
using NAZARAH_SHOP.ViewModels;

namespace NAZARAH_SHOP.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _db;

    public AccountController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (HttpContext.IsLoggedIn())
        {
            return HttpContext.IsAdmin()
                ? RedirectToAction("Dashboard", "Admin")
                : RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

        if (user == null || !PasswordHasher.VerifyPassword(model.Password, user.Password))
        {
            ModelState.AddModelError(string.Empty, "Invalid email address or password.");
            return View(model);
        }

        HttpContext.Session.SetInt32(Constants.SessionUserId, user.Id);
        HttpContext.Session.SetString(Constants.SessionUserName, user.FullName);
        HttpContext.Session.SetString(Constants.SessionUserEmail, user.Email);
        HttpContext.Session.SetString(Constants.SessionUserRole, user.Role);

        TempData["Success"] = $"Welcome back to Nazara Cafe, {user.FullName}!";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return string.Equals(user.Role, Constants.RoleAdmin, StringComparison.OrdinalIgnoreCase)
            ? RedirectToAction("Dashboard", "Admin")
            : RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (HttpContext.IsLoggedIn())
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var exists = await _db.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
        if (exists)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        var user = new User
        {
            FullName = model.FullName.Trim(),
            Email = normalizedEmail,
            Password = PasswordHasher.HashPassword(model.Password),
            Phone = model.Phone.Trim(),
            Address = model.Address.Trim(),
            Role = Constants.RoleCustomer,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        HttpContext.Session.SetInt32(Constants.SessionUserId, user.Id);
        HttpContext.Session.SetString(Constants.SessionUserName, user.FullName);
        HttpContext.Session.SetString(Constants.SessionUserEmail, user.Email);
        HttpContext.Session.SetString(Constants.SessionUserRole, user.Role);

        TempData["Success"] = $"Welcome to Nazara Cafe, {user.FullName}! Your account is ready.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        TempData["Success"] = "You have been signed out of Nazara Cafe.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}