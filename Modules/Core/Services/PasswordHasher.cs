using System.Security.Cryptography;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class PasswordHasher
{
    private const string AlgorithmName = "PBKDF2-SHA256";
    private const int IterationCount = 210_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string Hash(string plainPassword)
    {
        ValidatePassword(plainPassword);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            plainPassword,
            salt,
            IterationCount,
            HashAlgorithmName.SHA256,
            HashSize);

        return string.Join(
            '$',
            AlgorithmName,
            IterationCount,
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public bool MeetsPolicy(string? plainPassword)
    {
        return !string.IsNullOrWhiteSpace(plainPassword) &&
               plainPassword.Length is >= 8 and <= 256;
    }

    public bool Verify(string plainPassword, string encodedHash)
    {
        if (string.IsNullOrWhiteSpace(plainPassword) ||
            string.IsNullOrWhiteSpace(encodedHash))
        {
            return false;
        }

        var parts = encodedHash.Split(
            '$',
            StringSplitOptions.TrimEntries);

        if (parts.Length != 4 ||
            !string.Equals(
                parts[0],
                AlgorithmName,
                StringComparison.Ordinal) ||
            !int.TryParse(
                parts[1],
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out var iterations) ||
            iterations < 100_000)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expectedHash = Convert.FromBase64String(parts[3]);

            if (salt.Length < SaltSize ||
                expectedHash.Length < HashSize)
            {
                return false;
            }

            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                plainPassword,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(
                actualHash,
                expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static void ValidatePassword(string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(plainPassword) ||
            plainPassword.Length < 8)
        {
            throw new ArgumentException(
                "Password must contain at least eight characters.",
                nameof(plainPassword));
        }

        if (plainPassword.Length > 256)
        {
            throw new ArgumentException(
                "Password cannot exceed 256 characters.",
                nameof(plainPassword));
        }
    }
}
