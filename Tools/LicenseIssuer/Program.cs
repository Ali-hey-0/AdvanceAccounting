using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 4)
{
    Console.Error.WriteLine(
        "Usage: LicenseIssuer <fingerprint> <Free|Premium> " +
        "<expiration-utc> <private-key-pem>");
    return 1;
}

var fingerprint = NormalizeFingerprint(args[0]);

if (fingerprint.Length != 64)
{
    Console.Error.WriteLine(
        "The fingerprint must contain exactly 64 hexadecimal characters.");
    return 2;
}

if (!Enum.TryParse<LicenseType>(
        args[1],
        ignoreCase: true,
        out var licenseType))
{
    Console.Error.WriteLine(
        "License type must be Free or Premium.");
    return 3;
}

if (!DateTime.TryParse(
        args[2],
        System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.AssumeUniversal |
        System.Globalization.DateTimeStyles.AdjustToUniversal,
        out var expirationDate))
{
    Console.Error.WriteLine(
        "Expiration date must be a valid UTC date.");
    return 4;
}

if (expirationDate <= DateTime.UtcNow)
{
    Console.Error.WriteLine(
        "Expiration date must be in the future.");
    return 5;
}

var privateKeyPath = Path.GetFullPath(args[3]);

if (!File.Exists(privateKeyPath))
{
    Console.Error.WriteLine(
        $"Private key was not found: {privateKeyPath}");
    return 6;
}

var payload = JsonSerializer.SerializeToUtf8Bytes(
    new
    {
        version = 1,
        targetDeviceFingerprint = fingerprint,
        licenseType = (int)licenseType,
        expirationDate
    });

using var rsa = RSA.Create();
rsa.ImportFromPem(await File.ReadAllTextAsync(privateKeyPath));
var signature = rsa.SignData(
    payload,
    HashAlgorithmName.SHA256,
    RSASignaturePadding.Pss);
var licenseKey =
    $"AA1.{EncodeBase64Url(payload)}.{EncodeBase64Url(signature)}";

Console.WriteLine(licenseKey);
return 0;

static string NormalizeFingerprint(string value)
{
    return new string(value
        .Trim()
        .ToUpperInvariant()
        .Where(Uri.IsHexDigit)
        .ToArray());
}

static string EncodeBase64Url(byte[] value)
{
    return Convert.ToBase64String(value)
        .TrimEnd('=')
        .Replace('+', '-')
        .Replace('/', '_');
}

internal enum LicenseType
{
    Free = 0,
    Premium = 1
}
