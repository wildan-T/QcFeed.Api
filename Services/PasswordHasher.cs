using System.Security.Cryptography;
using System.Text;

namespace QcFeed.Api.Services;

/// <summary>
/// PBKDF2-HMAC-SHA256, format: pbkdf2_sha256$iterasi$salt$hash_base64
/// (sama dengan format password Django, jadi hash dari tabel user lama tetap bisa diverifikasi).
/// </summary>
public static class PasswordHasher
{
    const string Algo = "pbkdf2_sha256";
    const int DefaultIterations = 600_000;
    const int HashBytes = 32;

    public static string Hash(string password, int iterations = DefaultIterations)
    {
        var salt = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        var hash = Derive(password, salt, iterations, HashBytes);
        return $"{Algo}${iterations}${salt}${Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string stored)
    {
        try
        {
            var parts = stored.Split('$');
            if (parts.Length != 4 || parts[0] != Algo || !int.TryParse(parts[1], out var iter) || iter < 1) return false;
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Derive(password, parts[2], iter, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException) { return false; }
    }

    static byte[] Derive(string password, string salt, int iterations, int length) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(salt),
                                  iterations, HashAlgorithmName.SHA256, length);
}
