using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NAZARAH_SHOP.Data;
using NAZARAH_SHOP.Helpers;
using NAZARAH_SHOP.Models;
using NAZARAH_SHOP.Services;
using NAZARAH_SHOP.ViewModels;

namespace NAZARAH_SHOP.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notifications;

    public HomeController(ApplicationDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<IActionResult> Index(string? category = null, string? searchTerm = null)
    {
        var allProducts = await _db.Products.ToListAsync();

        var featured = allProducts
            .Where(p => p.IsFeatured)
            .OrderBy(p => p.Id)
            .Take(6)
            .ToList();

        var filtered = allProducts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(category) && !string.Equals(category, "All", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(p => string.Equals(p.Category, category, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            filtered = filtered.Where(p =>
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Category.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var vm = new HomeIndexViewModel
        {
            FeaturedProducts = featured,
            MenuPreview = filtered.OrderByDescending(p => p.IsFeatured).ThenBy(p => p.Id).Take(8).ToList(),
            Categories = Constants.Categories.ToList(),
            SelectedCategory = category,
            SearchTerm = searchTerm
        };

        return View(vm);
    }

    public async Task<IActionResult> Menu(string category = "All", string sortBy = "featured", string? searchTerm = null)
    {
        var query = _db.Products.AsQueryable();

        if (!string.IsNullOrWhiteSpace(category) && !string.Equals(category, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(p => p.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            var lowered = term.ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(lowered) ||
                p.Description.ToLower().Contains(lowered) ||
                p.Category.ToLower().Contains(lowered));
        }

        query = sortBy switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "name_asc" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.IsFeatured).ThenBy(p => p.Id)
        };

        var vm = new MenuViewModel
        {
            Products = await query.ToListAsync(),
            Categories = Constants.Categories.ToList(),
            SelectedCategory = string.IsNullOrWhiteSpace(category) ? "All" : category,
            SortBy = sortBy,
            SearchTerm = searchTerm
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
        {
            TempData["Error"] = "Requested cafe item was not found.";
            return RedirectToAction(nameof(Menu));
        }

        ViewBag.RelatedProducts = await _db.Products
            .Where(p => p.Category == product.Category && p.Id != product.Id)
            .Take(3)
            .ToListAsync();

        return View(product);
    }

    [HttpGet]
    public async Task<IActionResult> TrackOrder(string? orderNumber = null)
    {
        var vm = new TrackOrderViewModel
        {
            OrderNumber = orderNumber?.Trim().ToUpperInvariant(),
            Searched = !string.IsNullOrWhiteSpace(orderNumber)
        };

        if (!string.IsNullOrWhiteSpace(vm.OrderNumber))
        {
            var order = await _db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderNumber.ToUpper() == vm.OrderNumber);

            if (order == null)
            {
                vm.ErrorMessage = $"No order found matching \"{vm.OrderNumber}\". Please check your order code (e.g., NZR-2026-1001).";
            }
            else
            {
                PopulateTrackingDetails(vm, order);
            }
        }

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> GetOrderStatusJson(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return Json(new { found = false });
        }

        var normalized = orderNumber.Trim().ToUpperInvariant();
        var order = await _db.Orders
            .FirstOrDefaultAsync(o => o.OrderNumber.ToUpper() == normalized);

        if (order == null)
        {
            return Json(new { found = false });
        }

        var tempVm = new TrackOrderViewModel();
        PopulateTrackingDetails(tempVm, order);

        return Json(new
        {
            found = true,
            orderNumber = order.OrderNumber,
            orderStatus = order.OrderStatus,
            stepIndex = tempVm.CurrentStepIndex,
            stageMessage = tempVm.StageMessage,
            estimatedWindow = tempVm.EstimatedWindow,
            statusUpdatedAt = order.StatusUpdatedAt.ToLocalTime().ToString("hh:mm tt · dd MMM"),
            totalAmount = order.TotalAmount.ToPkr()
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications()
    {
        var userId = HttpContext.GetUserId();
        var isAdmin = HttpContext.IsAdmin();

        var cartCount = 0;
        if (userId.HasValue)
        {
            cartCount = await _db.CartItems
                .Where(c => c.UserId == userId.Value)
                .SumAsync(c => (int?)c.Quantity) ?? 0;
        }

        var (unreadCount, items) = await _notifications.GetUserNotificationsAsync(userId, isAdmin, 10);

        return Json(new
        {
            isLoggedIn = userId.HasValue,
            cartCount,
            unreadCount,
            items = items.Select(n => new
            {
                n.Id,
                n.Type,
                n.Title,
                n.Message,
                targetUrl = string.IsNullOrWhiteSpace(n.TargetUrl) ? "/Home/Index" : n.TargetUrl,
                n.IsRead,
                timeAgo = n.CreatedAt.ToRelativeTime()
            })
        });
    }

    [HttpPost]
    public async Task<IActionResult> MarkNotificationRead(int id)
    {
        await _notifications.MarkReadAsync(id, HttpContext.GetUserId(), HttpContext.IsAdmin());
        return Json(new { ok = true });
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllNotificationsRead()
    {
        await _notifications.MarkAllReadAsync(HttpContext.GetUserId(), HttpContext.IsAdmin());
        return Json(new { ok = true });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private static void PopulateTrackingDetails(TrackOrderViewModel vm, Order order)
    {
        vm.Order = order;
        var idx = Array.FindIndex(Constants.ActiveFlowStatuses,
            s => string.Equals(s, order.OrderStatus, StringComparison.OrdinalIgnoreCase));

        vm.CurrentStepIndex = idx >= 0 ? idx : 0;

        (vm.StageMessage, vm.EstimatedWindow) = order.OrderStatus switch
        {
            "Pending" => (
                "Order received by Nazara Cafe. Awaiting barista & kitchen confirmation.",
                "Est. 35 – 45 mins"
            ),
            "Confirmed" => (
                "Your order is confirmed and queued at our espresso bar & kitchen.",
                "Est. 30 – 40 mins"
            ),
            "Preparing" => (
                "Freshly ground beans, warm pastries, and signature plates are being crafted right now.",
                "Est. 20 – 30 mins"
            ),
            "Out for Delivery" => (
                "Your order is packed in insulated thermal carriers and on its way to you.",
                "Arriving in 10 – 15 mins"
            ),
            "Delivered" => (
                "Delivered fresh by Nazara Cafe. Enjoy every sip and bite!",
                "Completed"
            ),
            "Cancelled" => (
                "This order was cancelled. Contact Nazara Cafe support if you have questions.",
                "Cancelled"
            ),
            _ => (
                "Tracking active status for your Nazara Cafe order.",
                "Est. 30 – 45 mins"
            )
        };
    }
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}