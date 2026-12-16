using System.Security.Cryptography;
using System.Text;

namespace NAZARAH_SHOP.Helpers;

public static class PasswordHasher
{
    public static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    public static bool VerifyPassword(string inputPassword, string storedPassword)
    {
        if (string.IsNullOrEmpty(inputPassword) || string.IsNullOrEmpty(storedPassword))
        {
            return false;
        }

        var hashedInput = HashPassword(inputPassword);
        return string.Equals(hashedInput, storedPassword, StringComparison.OrdinalIgnoreCase)
               || string.Equals(inputPassword, storedPassword, StringComparison.Ordinal);
    }
}