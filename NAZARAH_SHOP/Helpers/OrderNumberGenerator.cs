using Microsoft.EntityFrameworkCore;
using NAZARAH_SHOP.Data;

namespace NAZARAH_SHOP.Helpers;

public static class OrderNumberGenerator
{
    public static async Task<string> GenerateAsync(ApplicationDbContext dbContext)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"NZR-{year}-";

        for (int attempt = 0; attempt < 20; attempt++)
        {
            var randomDigits = Random.Shared.Next(1000, 9999);
            var candidate = $"{prefix}{randomDigits}";
            var exists = await dbContext.Orders.AnyAsync(o => o.OrderNumber == candidate);
            if (!exists)
            {
                return candidate;
            }
        }

        return $"{prefix}{DateTime.UtcNow:HHmmss}";
    }
}