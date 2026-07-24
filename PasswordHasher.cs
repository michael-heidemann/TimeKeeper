using System.Security.Cryptography;

namespace TimeKeeper;

internal static class PasswordHasher
{
    public const int Iterations = 210_000;
    private const int SaltSize = 32;
    private const int HashSize = 32;

    public static (string Hash, string Salt, int Iterations) Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA512, HashSize);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt), Iterations);
    }

    public static bool Verify(string password, string expectedHash, string encodedSalt, int iterations)
    {
        try
        {
            var expected = Convert.FromBase64String(expectedHash);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(encodedSalt), iterations,
                HashAlgorithmName.SHA512, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException) { return false; }
    }
}
