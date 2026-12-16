namespace NAZARAH_SHOP.Helpers;

public static class Constants
{
    public const string SessionUserId = "Nazara_UserId";
    public const string SessionUserName = "Nazara_UserName";
    public const string SessionUserEmail = "Nazara_UserEmail";
    public const string SessionUserRole = "Nazara_UserRole";

    public const string RoleAdmin = "Admin";
    public const string RoleCustomer = "Customer";

    public static readonly string[] Categories =
    [
        "Specialty Coffee",
        "Artisan Pastries",
        "Signature Burgers & Wraps",
        "Desserts & Shakes",
        "Breakfast Platters"
    ];

    public static readonly string[] PaymentMethods =
    [
        "Cash on Delivery",
        "JazzCash",
        "EasyPaisa",
        "Raast"
    ];

    public static readonly string[] OrderStatuses =
    [
        "Pending",
        "Confirmed",
        "Preparing",
        "Out for Delivery",
        "Delivered",
        "Cancelled"
    ];

    public static readonly string[] ActiveFlowStatuses =
    [
        "Pending",
        "Confirmed",
        "Preparing",
        "Out for Delivery",
        "Delivered"
    ];

    public const decimal StandardDeliveryFee = 150m;
    public const decimal FreeDeliveryThreshold = 3500m;
}