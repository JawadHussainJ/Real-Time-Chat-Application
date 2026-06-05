using System.Security.Cryptography;
using System.Text;

namespace DBChatApp.Services;

public static class PasswordHasher
{
    public static string Hash(string value)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }

    public static bool Verify(string value, string hash) => string.Equals(Hash(value), hash, StringComparison.OrdinalIgnoreCase);
}
