using Microsoft.EntityFrameworkCore;
using NAZARAH_SHOP.Helpers;
using NAZARAH_SHOP.Models;

namespace NAZARAH_SHOP.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (!await db.Users.AnyAsync())
        {
            var admin = new User
            {
                FullName = "Nazara Head Barista & Admin",
                Email = "admin@nazaracafe.com",
                Password = PasswordHasher.HashPassword("Nazara@123"),
                Phone = "+92 300 8459201",
                Address = "Gulberg Boulevard, Main Cafe Lounge",
                Role = Constants.RoleAdmin,
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            };

            var customer = new User
            {
                FullName = "Zainab Tariq",
                Email = "customer@nazaracafe.com",
                Password = PasswordHasher.HashPassword("Customer@123"),
                Phone = "+92 321 6741190",
                Address = "House 18-B, Model Town Extension",
                Role = Constants.RoleCustomer,
                CreatedAt = DateTime.UtcNow.AddDays(-7)
            };

            db.Users.AddRange(admin, customer);
            await db.SaveChangesAsync();
        }

        if (!await db.Products.AnyAsync())
        {
            var products = new List<Product>
            {
                new()
                {
                    Name = "Nazarah Signature Espresso",
                    Category = "Specialty Coffee",
                    Price = 650m,
                    Stock = 60,
                    ServingSize = "Double Shot (60ml)",
                    IsFeatured = true,
                    Description = "Velvety single-origin espresso pulled with golden crema, notes of dark cocoa and roasted hazelnut.",
                    ImageUrl = "https://images.unsplash.com/photo-1510591509098-f4fdc6d0ff04?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Cardamom Gold Cortado",
                    Category = "Specialty Coffee",
                    Price = 820m,
                    Stock = 45,
                    ServingSize = "Regular (150ml)",
                    IsFeatured = true,
                    Description = "Equal parts bold espresso and silky steamed milk infused with freshly crushed green cardamom.",
                    ImageUrl = "https://images.unsplash.com/photo-1572442388796-11668a67e53d?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Smoked Caramel Velvet Latte",
                    Category = "Specialty Coffee",
                    Price = 950m,
                    Stock = 50,
                    ServingSize = "Large (350ml)",
                    IsFeatured = false,
                    Description = "House-made burnt caramel reduction folded into rich micro-foam and double-ristretto espresso.",
                    ImageUrl = "https://images.unsplash.com/photo-1461023058943-07fcbe16d735?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "French Butter Croissant",
                    Category = "Artisan Pastries",
                    Price = 580m,
                    Stock = 35,
                    ServingSize = "1 Piece",
                    IsFeatured = true,
                    Description = "Flaky, honeycomb-layered laminated pastry baked every morning with cultured Normandy-style butter.",
                    ImageUrl = "https://images.unsplash.com/photo-1555507036-ab1f4038808a?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Pistachio Rose Danish",
                    Category = "Artisan Pastries",
                    Price = 740m,
                    Stock = 28,
                    ServingSize = "1 Piece",
                    IsFeatured = true,
                    Description = "Crisp pastry crown filled with roasted Iranian pistachio frangipane and delicate rose glaze.",
                    ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Dark Chocolate Pain Suisse",
                    Category = "Artisan Pastries",
                    Price = 790m,
                    Stock = 30,
                    ServingSize = "1 Piece",
                    IsFeatured = false,
                    Description = "Swirled brioche dough layered with vanilla pastry cream and 70% dark chocolate batons.",
                    ImageUrl = "https://images.unsplash.com/photo-1530610476181-d83430b64dcd?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Truffle Mushroom Brioche Burger",
                    Category = "Signature Burgers & Wraps",
                    Price = 1480m,
                    Stock = 40,
                    ServingSize = "Full Platter",
                    IsFeatured = true,
                    Description = "Char-seared wagyu-style beef patty, caramelized onions, aged cheddar, and black truffle aioli on toasted brioche.",
                    ImageUrl = "https://images.unsplash.com/photo-1568901346375-23c9450c58cd?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Crispy Harissa Chicken Wrap",
                    Category = "Signature Burgers & Wraps",
                    Price = 1190m,
                    Stock = 42,
                    ServingSize = "1 Large Wrap",
                    IsFeatured = false,
                    Description = "Golden fried chicken tenders, herb slaw, pickled jalapeños, and garlic crema in warm flatbread.",
                    ImageUrl = "https://images.unsplash.com/photo-1626700051175-6818013e1d4f?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Belgian Dark Ganache Tart",
                    Category = "Desserts & Shakes",
                    Price = 990m,
                    Stock = 25,
                    ServingSize = "1 Slice",
                    IsFeatured = true,
                    Description = "Silky Belgian chocolate ganache in a crisp cocoa shortcrust shell topped with sea salt flakes.",
                    ImageUrl = "https://images.unsplash.com/photo-1578985545062-69928b1d9587?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Lotus Biscoff Espresso Shake",
                    Category = "Desserts & Shakes",
                    Price = 1050m,
                    Stock = 38,
                    ServingSize = "Large (400ml)",
                    IsFeatured = false,
                    Description = "Blended vanilla bean ice cream, spiced speculoos biscuits, and a shot of chilled espresso.",
                    ImageUrl = "https://images.unsplash.com/photo-1572490122747-3968b75cc699?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Nazarah Royal Morning Platter",
                    Category = "Breakfast Platters",
                    Price = 1690m,
                    Stock = 32,
                    ServingSize = "Serves 1–2",
                    IsFeatured = true,
                    Description = "Herb-basted eggs, sourdough toast, avocado mash, grilled sausage links, roasted tomatoes, and hash browns.",
                    ImageUrl = "https://images.unsplash.com/photo-1533089860892-a7c6f0a88666?auto=format&fit=crop&w=900&q=80"
                },
                new()
                {
                    Name = "Sourdough Avocado & Poached Egg",
                    Category = "Breakfast Platters",
                    Price = 1250m,
                    Stock = 36,
                    ServingSize = "1 Plate",
                    IsFeatured = false,
                    Description = "Thick-cut artisan sourdough topped with smashed Hass avocado, chili flakes, feta crumbles, and poached eggs.",
                    ImageUrl = "https://images.unsplash.com/photo-1525351484163-7529414344d8?auto=format&fit=crop&w=900&q=80"
                }
            };

            db.Products.AddRange(products);
            await db.SaveChangesAsync();
        }

        if (!await db.Orders.AnyAsync())
        {
            var customer = await db.Users.FirstAsync(u => u.Email == "customer@nazaracafe.com");
            var coffee = await db.Products.FirstAsync(p => p.Name == "Nazarah Signature Espresso");
            var croissant = await db.Products.FirstAsync(p => p.Name == "French Butter Croissant");
            var tart = await db.Products.FirstAsync(p => p.Name == "Belgian Dark Ganache Tart");

            var sampleOrder = new Order
            {
                OrderNumber = "NZR-2026-1001",
                UserId = customer.Id,
                CustomerName = customer.FullName,
                Phone = customer.Phone,
                DeliveryAddress = customer.Address,
                PaymentMethod = "JazzCash",
                TransactionReference = "JC-884920145",
                TotalAmount = (coffee.Price * 2) + croissant.Price + tart.Price + Constants.StandardDeliveryFee,
                OrderStatus = "Preparing",
                OrderDate = DateTime.UtcNow.AddMinutes(-22),
                StatusUpdatedAt = DateTime.UtcNow.AddMinutes(-8),
                OrderItems = new List<OrderItem>
                {
                    new()
                    {
                        ProductId = coffee.Id,
                        ProductName = coffee.Name,
                        Quantity = 2,
                        UnitPrice = coffee.Price
                    },
                    new()
                    {
                        ProductId = croissant.Id,
                        ProductName = croissant.Name,
                        Quantity = 1,
                        UnitPrice = croissant.Price
                    },
                    new()
                    {
                        ProductId = tart.Id,
                        ProductName = tart.Name,
                        Quantity = 1,
                        UnitPrice = tart.Price
                    }
                }
            };

            db.Orders.Add(sampleOrder);
            await db.SaveChangesAsync();

            db.Notifications.AddRange(
                new Notification
                {
                    UserId = customer.Id,
                    ForAdmin = false,
                    Type = "OrderStatus",
                    Title = "Order #NZR-2026-1001 is Preparing",
                    Message = "Our baristas & kitchen chefs are crafting your order fresh at Nazara Cafe.",
                    TargetUrl = "/Home/TrackOrder?orderNumber=NZR-2026-1001",
                    OrderNumber = "NZR-2026-1001",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-8)
                },
                new Notification
                {
                    UserId = null,
                    ForAdmin = true,
                    Type = "Checkout",
                    Title = "New Order #NZR-2026-1001",
                    Message = $"Order placed by {customer.FullName} — {sampleOrder.TotalAmount.ToPkr()} via JazzCash.",
                    TargetUrl = "/Admin/Orders",
                    OrderNumber = "NZR-2026-1001",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-22)
                }
            );
            await db.SaveChangesAsync();
        }
    }
}