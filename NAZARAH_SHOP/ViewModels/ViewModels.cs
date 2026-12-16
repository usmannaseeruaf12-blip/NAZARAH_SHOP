using System.ComponentModel.DataAnnotations;
using NAZARAH_SHOP.Models;

namespace NAZARAH_SHOP.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Phone]
    [StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(300)]
    public string Address { get; set; } = string.Empty;
}

public class HomeIndexViewModel
{
    public List<Product> FeaturedProducts { get; set; } = new();
    public List<Product> MenuPreview { get; set; } = new();
    public List<string> Categories { get; set; } = new();
    public string? SelectedCategory { get; set; }
    public string? SearchTerm { get; set; }
}

public class MenuViewModel
{
    public List<Product> Products { get; set; } = new();
    public List<string> Categories { get; set; } = new();
    public string SelectedCategory { get; set; } = "All";
    public string SortBy { get; set; } = "featured";
    public string? SearchTerm { get; set; }
}

public class CartSummaryViewModel
{
    public List<CartItem> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal GrandTotal { get; set; }
    public int TotalQuantity { get; set; }
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Recipient name is required.")]
    [StringLength(120)]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone]
    [StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Delivery address is required.")]
    [StringLength(350)]
    public string DeliveryAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a payment method.")]
    [StringLength(40)]
    public string PaymentMethod { get; set; } = "Cash on Delivery";

    [StringLength(100)]
    public string? TransactionReference { get; set; }

    public List<CartItem> CartItems { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal GrandTotal { get; set; }
}

public class TrackOrderViewModel
{
    public string? OrderNumber { get; set; }
    public Order? Order { get; set; }
    public bool Searched { get; set; }
    public string? ErrorMessage { get; set; }
    public int CurrentStepIndex { get; set; }
    public string StageMessage { get; set; } = string.Empty;
    public string EstimatedWindow { get; set; } = string.Empty;
}

public class AdminDashboardViewModel
{
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int TotalProducts { get; set; }
    public int RegisteredCustomers { get; set; }
    public List<Order> RecentOrders { get; set; } = new();
}