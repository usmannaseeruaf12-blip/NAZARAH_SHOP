using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NAZARAH_SHOP.Data;
using NAZARAH_SHOP.Helpers;
using NAZARAH_SHOP.Models;
using NAZARAH_SHOP.Services;
using NAZARAH_SHOP.ViewModels;

namespace NAZARAH_SHOP.Controllers;

public class CartController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notifications;

    public CartController(ApplicationDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<IActionResult> Index()
    {
        var userId = HttpContext.GetUserId();
        if (!userId.HasValue)
        {
            TempData["Error"] = "Please sign in to view your Nazara Cafe cart.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
        }

        var vm = await BuildCartSummaryAsync(userId.Value);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
    {
        var wantsJson = Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
                        Request.Headers.Accept.Any(a => a != null && a.Contains("application/json"));

        var userId = HttpContext.GetUserId();
        if (!userId.HasValue)
        {
            var loginUrl = Url.Action("Login", "Account", new { returnUrl = Url.Action("Menu", "Home") }) ?? "/Account/Login";
            if (wantsJson)
            {
                return Json(new { success = false, requireLogin = true, loginUrl, message = "Please sign in first to add items to your cart." });
            }
            TempData["Error"] = "Please sign in first to add items to your cart.";
            return Redirect(loginUrl);
        }

        if (quantity < 1) quantity = 1;

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product == null)
        {
            if (wantsJson) return Json(new { success = false, message = "Menu item not found." });
            TempData["Error"] = "Menu item not found.";
            return RedirectToAction("Menu", "Home");
        }

        if (product.Stock < quantity)
        {
            var msg = product.Stock == 0
                ? $"{product.Name} is currently sold out."
                : $"Only {product.Stock} of {product.Name} available in stock.";
            if (wantsJson) return Json(new { success = false, message = msg });
            TempData["Error"] = msg;
            return RedirectToAction("Details", "Home", new { id = productId });
        }

        var existingItem = await _db.CartItems
            .FirstOrDefaultAsync(c => c.UserId == userId.Value && c.ProductId == productId);

        if (existingItem != null)
        {
            var newQty = existingItem.Quantity + quantity;
            if (newQty > product.Stock)
            {
                var msg = $"Cannot add more. Only {product.Stock} of {product.Name} available.";
                if (wantsJson) return Json(new { success = false, message = msg });
                TempData["Error"] = msg;
                return RedirectToAction(nameof(Index));
            }
            existingItem.Quantity = newQty;
            existingItem.AddedAt = DateTime.UtcNow;
        }
        else
        {
            _db.CartItems.Add(new CartItem
            {
                UserId = userId.Value,
                ProductId = productId,
                Quantity = quantity,
                AddedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();

        var totalCartItems = await _db.CartItems
            .Where(c => c.UserId == userId.Value)
            .SumAsync(c => (int?)c.Quantity) ?? 0;

        var messageText = $"{quantity}x {product.Name} added to your cart (Cart Total: {totalCartItems} items).";

        await _notifications.CreateCustomerNotificationAsync(
            userId: userId.Value,
            type: "Cart",
            title: "Item Added to Cart",
            message: messageText,
            targetUrl: "/Cart/Index");

        var unreadCount = await _db.Notifications
            .CountAsync(n => !n.ForAdmin && n.UserId == userId.Value && !n.IsRead);

        if (wantsJson)
        {
            return Json(new
            {
                success = true,
                message = messageText,
                cartCount = totalCartItems,
                unreadCount
            });
        }

        TempData["Success"] = messageText;
        var referer = Request.Headers.Referer.ToString();
        if (!string.IsNullOrWhiteSpace(referer) && Url.IsLocalUrl(referer))
        {
            return Redirect(referer);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
    {
        var userId = HttpContext.GetUserId();
        if (!userId.HasValue) return RedirectToAction("Login", "Account");

        var item = await _db.CartItems
            .Include(c => c.Product)
            .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId.Value);

        if (item == null) return RedirectToAction(nameof(Index));

        if (quantity <= 0)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{item.Product?.Name ?? "Item"} removed from your cart.";
            return RedirectToAction(nameof(Index));
        }

        if (item.Product != null && quantity > item.Product.Stock)
        {
            TempData["Error"] = $"Only {item.Product.Stock} available for {item.Product.Name}.";
            return RedirectToAction(nameof(Index));
        }

        item.Quantity = quantity;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Cart quantity updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        var userId = HttpContext.GetUserId();
        if (!userId.HasValue) return RedirectToAction("Login", "Account");

        var item = await _db.CartItems
            .Include(c => c.Product)
            .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId.Value);

        if (item != null)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Removed {item.Product?.Name ?? "item"} from cart.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var userId = HttpContext.GetUserId();
        if (!userId.HasValue)
        {
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Cart") });
        }

        var summary = await BuildCartSummaryAsync(userId.Value);
        if (summary.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty. Add items from the menu before checking out.";
            return RedirectToAction("Menu", "Home");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId.Value);

        var vm = new CheckoutViewModel
        {
            CustomerName = user?.FullName ?? string.Empty,
            Phone = user?.Phone ?? string.Empty,
            DeliveryAddress = user?.Address ?? string.Empty,
            PaymentMethod = "Cash on Delivery",
            CartItems = summary.Items,
            Subtotal = summary.Subtotal,
            DeliveryFee = summary.DeliveryFee,
            GrandTotal = summary.GrandTotal
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        var userId = HttpContext.GetUserId();
        if (!userId.HasValue)
        {
            return RedirectToAction("Login", "Account");
        }

        var summary = await BuildCartSummaryAsync(userId.Value);
        model.CartItems = summary.Items;
        model.Subtotal = summary.Subtotal;
        model.DeliveryFee = summary.DeliveryFee;
        model.GrandTotal = summary.GrandTotal;

        if (summary.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Menu", "Home");
        }

        var isDigitalWallet = model.PaymentMethod is "JazzCash" or "EasyPaisa" or "Raast";
        if (isDigitalWallet && string.IsNullOrWhiteSpace(model.TransactionReference))
        {
            ModelState.AddModelError(nameof(model.TransactionReference),
                $"Please enter your {model.PaymentMethod} Transaction ID (TID) / reference.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        foreach (var item in summary.Items)
        {
            if (item.Product == null || item.Product.Stock < item.Quantity)
            {
                TempData["Error"] = $"Insufficient stock for {item.Product?.Name ?? "an item"}. Please review your cart.";
                return RedirectToAction(nameof(Index));
            }
        }

        var orderNumber = await OrderNumberGenerator.GenerateAsync(_db);
        var now = DateTime.UtcNow;

        var order = new Order
        {
            OrderNumber = orderNumber,
            UserId = userId.Value,
            CustomerName = model.CustomerName.Trim(),
            Phone = model.Phone.Trim(),
            DeliveryAddress = model.DeliveryAddress.Trim(),
            PaymentMethod = model.PaymentMethod,
            TransactionReference = isDigitalWallet ? model.TransactionReference?.Trim() : null,
            TotalAmount = summary.GrandTotal,
            OrderStatus = "Pending",
            OrderDate = now,
            StatusUpdatedAt = now,
            OrderItems = summary.Items.Select(ci => new OrderItem
            {
                ProductId = ci.ProductId,
                ProductName = ci.Product!.Name,
                Quantity = ci.Quantity,
                UnitPrice = ci.Product.Price
            }).ToList()
        };

        foreach (var item in summary.Items)
        {
            item.Product!.Stock -= item.Quantity;
        }

        _db.Orders.Add(order);
        _db.CartItems.RemoveRange(summary.Items);
        await _db.SaveChangesAsync();

        var trackUrl = $"/Home/TrackOrder?orderNumber={order.OrderNumber}";

        await _notifications.CreateCustomerNotificationAsync(
            userId: userId.Value,
            type: "Checkout",
            title: $"Order #{order.OrderNumber} Confirmed!",
            message: $"Order #{order.OrderNumber} Confirmed! Your cafe order is received and being reviewed.",
            targetUrl: trackUrl,
            orderNumber: order.OrderNumber);

        await _notifications.CreateAdminNotificationAsync(
            type: "Checkout",
            title: $"New Order #{order.OrderNumber}",
            message: $"New Order #{order.OrderNumber} placed by {order.CustomerName} — {order.TotalAmount.ToPkr()}",
            targetUrl: "/Admin/Orders",
            orderNumber: order.OrderNumber);

        TempData["Success"] = $"Order #{order.OrderNumber} placed successfully!";
        return RedirectToAction(nameof(OrderConfirmation), new { orderNumber = order.OrderNumber });
    }

    [HttpGet]
    public async Task<IActionResult> OrderConfirmation(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return RedirectToAction(nameof(MyOrders));
        }

        var order = await _db.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

        if (order == null)
        {
            return RedirectToAction(nameof(MyOrders));
        }

        return View(order);
    }

    [HttpGet]
    public async Task<IActionResult> MyOrders()
    {
        var userId = HttpContext.GetUserId();
        if (!userId.HasValue)
        {
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("MyOrders", "Cart") });
        }

        var orders = await _db.Orders
            .Include(o => o.OrderItems)
            .Where(o => o.UserId == userId.Value)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        return View(orders);
    }

    private async Task<CartSummaryViewModel> BuildCartSummaryAsync(int userId)
    {
        var items = await _db.CartItems
            .Include(c => c.Product)
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Id)
            .ToListAsync();

        var subtotal = items.Sum(i => (i.Product?.Price ?? 0m) * i.Quantity);
        var deliveryFee = subtotal == 0m || subtotal >= Constants.FreeDeliveryThreshold
            ? 0m
            : Constants.StandardDeliveryFee;

        return new CartSummaryViewModel
        {
            Items = items,
            Subtotal = subtotal,
            DeliveryFee = deliveryFee,
            GrandTotal = subtotal + deliveryFee,
            TotalQuantity = items.Sum(i => i.Quantity)
        };
    }
}