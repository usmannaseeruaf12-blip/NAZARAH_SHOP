using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NAZARAH_SHOP.Data;
using NAZARAH_SHOP.Helpers;
using NAZARAH_SHOP.Models;
using NAZARAH_SHOP.Services;
using NAZARAH_SHOP.ViewModels;

namespace NAZARAH_SHOP.Controllers;

[AdminOnly]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notifications;

    public AdminController(ApplicationDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<IActionResult> Dashboard()
    {
        var orders = await _db.Orders
            .Include(o => o.OrderItems)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        var vm = new AdminDashboardViewModel
        {
            TotalRevenue = orders.Where(o => o.OrderStatus != "Cancelled").Sum(o => o.TotalAmount),
            TotalOrders = orders.Count,
            PendingOrders = orders.Count(o => o.OrderStatus is "Pending" or "Confirmed" or "Preparing"),
            TotalProducts = await _db.Products.CountAsync(),
            RegisteredCustomers = await _db.Users.CountAsync(u => u.Role == Constants.RoleCustomer),
            RecentOrders = orders.Take(6).ToList()
        };

        return View(vm);
    }

    public async Task<IActionResult> Products(string? category = null, string? searchTerm = null)
    {
        var query = _db.Products.AsQueryable();

        if (!string.IsNullOrWhiteSpace(category) && category != "All")
        {
            query = query.Where(p => p.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            var lowered = term.ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(lowered) || p.Category.ToLower().Contains(lowered));
        }

        ViewBag.Categories = Constants.Categories;
        ViewBag.SelectedCategory = category ?? "All";
        ViewBag.SearchTerm = searchTerm;

        var list = await query.OrderBy(p => p.Category).ThenBy(p => p.Name).ToListAsync();
        return View(list);
    }

    [HttpGet]
    public IActionResult CreateProduct()
    {
        ViewBag.Categories = Constants.Categories;
        return View(new Product
        {
            Category = Constants.Categories[0],
            ServingSize = "Regular",
            Stock = 25,
            IsFeatured = false,
            ImageUrl = "https://images.unsplash.com/photo-1510591509098-f4fdc6d0ff04?auto=format&fit=crop&w=900&q=80"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(Product model)
    {
        ViewBag.Categories = Constants.Categories;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.Name = model.Name.Trim();
        model.ServingSize = string.IsNullOrWhiteSpace(model.ServingSize) ? "Regular" : model.ServingSize.Trim();
        model.ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl)
            ? "https://images.unsplash.com/photo-1510591509098-f4fdc6d0ff04?auto=format&fit=crop&w=900&q=80"
            : model.ImageUrl.Trim();

        _db.Products.Add(model);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{model.Name}\" added to Nazara Cafe menu.";
        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> EditProduct(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction(nameof(Products));
        }

        ViewBag.Categories = Constants.Categories;
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(int id, Product model)
    {
        ViewBag.Categories = Constants.Categories;

        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existing = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (existing == null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction(nameof(Products));
        }

        existing.Name = model.Name.Trim();
        existing.Category = model.Category;
        existing.Price = model.Price;
        existing.Stock = model.Stock;
        existing.ServingSize = string.IsNullOrWhiteSpace(model.ServingSize) ? "Regular" : model.ServingSize.Trim();
        existing.IsFeatured = model.IsFeatured;
        existing.Description = model.Description?.Trim() ?? string.Empty;
        existing.ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? existing.ImageUrl : model.ImageUrl.Trim();

        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{existing.Name}\" updated successfully.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction(nameof(Products));
        }

        var hasOrderItems = await _db.OrderItems.AnyAsync(oi => oi.ProductId == id);
        if (hasOrderItems)
        {
            TempData["Error"] = $"Cannot delete \"{product.Name}\" because it appears in existing orders. Set its stock to 0 instead.";
            return RedirectToAction(nameof(Products));
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{product.Name}\" removed from menu.";
        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> Orders(string? status = null)
    {
        var query = _db.Orders
            .Include(o => o.OrderItems)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && status != "All")
        {
            query = query.Where(o => o.OrderStatus == status);
        }

        ViewBag.OrderStatuses = Constants.OrderStatuses;
        ViewBag.SelectedStatus = status ?? "All";

        var orders = await query.OrderByDescending(o => o.OrderDate).ToListAsync();
        return View(orders);
    }

    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await _db.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            TempData["Error"] = "Order not found.";
            return RedirectToAction(nameof(Orders));
        }

        ViewBag.OrderStatuses = Constants.OrderStatuses;
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int id, string newStatus, string? returnTo = null)
    {
        if (!Constants.OrderStatuses.Contains(newStatus))
        {
            TempData["Error"] = "Invalid order status selected.";
            return RedirectToAction(nameof(Orders));
        }

        var order = await _db.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            TempData["Error"] = "Order not found.";
            return RedirectToAction(nameof(Orders));
        }

        if (!string.Equals(order.OrderStatus, newStatus, StringComparison.OrdinalIgnoreCase))
        {
            if (newStatus == "Cancelled" && order.OrderStatus != "Cancelled")
            {
                foreach (var item in order.OrderItems)
                {
                    var prod = await _db.Products.FirstOrDefaultAsync(p => p.Id == item.ProductId);
                    if (prod != null)
                    {
                        prod.Stock += item.Quantity;
                    }
                }
            }

            order.OrderStatus = newStatus;
            order.StatusUpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            var statusMessage = newStatus switch
            {
                "Confirmed" => $"Your order #{order.OrderNumber} has been confirmed by Nazara Cafe.",
                "Preparing" => $"Order #{order.OrderNumber} is now being freshly prepared by our team.",
                "Out for Delivery" => $"Order #{order.OrderNumber} is out for delivery to your address!",
                "Delivered" => $"Order #{order.OrderNumber} has been marked as Delivered. Thank you!",
                "Cancelled" => $"Order #{order.OrderNumber} was cancelled.",
                _ => $"Order #{order.OrderNumber} status updated to {newStatus}."
            };

            await _notifications.CreateCustomerNotificationAsync(
                userId: order.UserId,
                type: "OrderStatus",
                title: $"Order #{order.OrderNumber} — {newStatus}",
                message: statusMessage,
                targetUrl: $"/Home/TrackOrder?orderNumber={order.OrderNumber}",
                orderNumber: order.OrderNumber);
        }

        TempData["Success"] = $"Order #{order.OrderNumber} status is now \"{newStatus}\".";

        if (string.Equals(returnTo, "Details", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction(nameof(OrderDetails), new { id });
        }
        return RedirectToAction(nameof(Orders));
    }

    public async Task<IActionResult> Users()
    {
        var users = await _db.Users
            .OrderByDescending(u => u.Role == Constants.RoleAdmin)
            .ThenByDescending(u => u.CreatedAt)
            .ToListAsync();

        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserRole(int id)
    {
        var currentUserId = HttpContext.GetUserId();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            TempData["Error"] = "User not found.";
            return RedirectToAction(nameof(Users));
        }

        if (currentUserId == user.Id)
        {
            TempData["Error"] = "You cannot demote your own active Admin account.";
            return RedirectToAction(nameof(Users));
        }

        user.Role = string.Equals(user.Role, Constants.RoleAdmin, StringComparison.OrdinalIgnoreCase)
            ? Constants.RoleCustomer
            : Constants.RoleAdmin;

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Updated {user.FullName}'s role to {user.Role}.";
        return RedirectToAction(nameof(Users));
    }
}