using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Data;

public static class PasswordHashing
{
    private static readonly PasswordHasher<UserAccount> Hasher = new();

    public static string HashPassword(
        UserAccount user,
        string password)
    {
        return Hasher.HashPassword(user, password);
    }

    public static PasswordVerificationResult VerifyPassword(
        UserAccount user,
        string password)
    {
        if (string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return PasswordVerificationResult.Failed;
        }

        // Hỗ trợ mật khẩu SHA256 đã tạo trong SQL trước đó
        if (user.PasswordHash.Length == 64 &&
            user.PasswordHash.All(Uri.IsHexDigit))
        {
            byte[] storedHash =
                Convert.FromHexString(user.PasswordHash);

            byte[] inputHash =
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(password));

            return CryptographicOperations.FixedTimeEquals(
                storedHash,
                inputHash)
                ? PasswordVerificationResult.SuccessRehashNeeded
                : PasswordVerificationResult.Failed;
        }

        // Kiểm tra mật khẩu theo ASP.NET PasswordHasher
        try
        {
            return Hasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                password);
        }
        catch (FormatException)
        {
            return PasswordVerificationResult.Failed;
        }
    }
}