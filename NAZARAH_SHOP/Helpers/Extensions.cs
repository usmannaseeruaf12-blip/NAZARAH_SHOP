using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace NAZARAH_SHOP.Helpers;

public static class Extensions
{
    private static readonly CultureInfo PkrCulture = new("en-PK");

    public static string ToPkr(this decimal amount)
    {
        return $"PKR {amount.ToString("N0", PkrCulture)}";
    }

    public static int? GetUserId(this HttpContext context)
    {
        return context.Session.GetInt32(Constants.SessionUserId);
    }

    public static string? GetUserName(this HttpContext context)
    {
        return context.Session.GetString(Constants.SessionUserName);
    }

    public static string? GetUserEmail(this HttpContext context)
    {
        return context.Session.GetString(Constants.SessionUserEmail);
    }

    public static string GetUserRole(this HttpContext context)
    {
        return context.Session.GetString(Constants.SessionUserRole) ?? Constants.RoleCustomer;
    }

    public static bool IsLoggedIn(this HttpContext context)
    {
        return context.GetUserId().HasValue;
    }

    public static bool IsAdmin(this HttpContext context)
    {
        return context.IsLoggedIn() &&
               string.Equals(context.GetUserRole(), Constants.RoleAdmin, StringComparison.OrdinalIgnoreCase);
    }

    public static string ToRelativeTime(this DateTime utcDateTime)
    {
        var span = DateTime.UtcNow - utcDateTime;
        if (span.TotalSeconds < 60) return "Just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays}d ago";
        return utcDateTime.ToLocalTime().ToString("dd MMM");
    }
}