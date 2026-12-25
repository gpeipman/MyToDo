using System.Security.Cryptography;
using MyToDo.Application.Abstractions;

namespace MyToDo.Infrastructure;

/// <summary>
/// PBKDF2-SHA256 password hashing. The iteration count is stored inside the hash
/// (<c>pbkdf2-sha256$&lt;iterations&gt;$&lt;hash&gt;</c>) so it can be raised later without breaking
/// existing accounts: older hashes keep verifying and are upgraded on the next sign-in.
/// A bare base64 hash is a legacy hash created with 100 000 iterations.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const string Prefix = "pbkdf2-sha256";
    private const int LegacyIterations = 100_000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;

    public const int DefaultIterations = 600_000;

    private readonly int _iterations;

    public PasswordHasher(int iterations = DefaultIterations)
    {
        if (iterations <= 0) throw new ArgumentOutOfRangeException(nameof(iterations));
        _iterations = iterations;
    }

    public (string Hash, string Salt) Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, _iterations, HashAlgorithmName.SHA256, HashBytes);
        return ($"{Prefix}${_iterations}${Convert.ToBase64String(hash)}", Convert.ToBase64String(salt));
    }

    public bool Verify(string password, string hash, string salt)
    {
        if (!TryParse(hash, out var iterations, out var expected)) return false;
        try
        {
            var saltBytes = Convert.FromBase64String(salt);
            var actual = Rfc2898DeriveBytes.Pbkdf2(
                password, saltBytes, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public bool NeedsRehash(string hash) =>
        !TryParse(hash, out var iterations, out _) || iterations < _iterations;

    private static bool TryParse(string hash, out int iterations, out byte[] expected)
    {
        iterations = LegacyIterations;
        expected = [];
        if (string.IsNullOrWhiteSpace(hash)) return false;

        var parts = hash.Split('$');
        try
        {
            if (parts.Length == 3 && parts[0] == Prefix && int.TryParse(parts[1], out var parsed) && parsed > 0)
            {
                iterations = parsed;
                expected = Convert.FromBase64String(parts[2]);
            }
            else if (parts.Length == 1)
            {
                expected = Convert.FromBase64String(hash);
            }
            else
            {
                return false;
            }
        }
        catch (FormatException)
        {
            return false;
        }

        return expected.Length > 0;
    }
}
