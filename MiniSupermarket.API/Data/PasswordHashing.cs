using System.Buffers.Binary;
using System.Security.Cryptography;

namespace MiniSupermarket.API.Data;

internal static class PasswordHashing
{
    private const int Iterations = 120_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static string Hash(string password)
    {
        return Hash(password, RandomNumberGenerator.GetBytes(SaltSize));
    }

    public static string HashSeed(string password, int seed)
    {
        byte[] salt = new byte[SaltSize];
        BinaryPrimitives.WriteInt32LittleEndian(salt, seed);
        return Hash(password, salt);
    }

    public static bool Verify(string password, string stored)
    {
        string[] parts = stored.Split(':');
        if (parts.Length != 3 || !int.TryParse(parts[0], out int iterations))
            return false;

        try
        {
            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] expected = Convert.FromBase64String(parts[2]);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string Hash(string password, byte[] salt)
    {
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"{Iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }
}
