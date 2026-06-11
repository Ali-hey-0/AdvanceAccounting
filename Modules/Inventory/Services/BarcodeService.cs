using AdvancedAccounting.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace AdvancedAccounting.Modules.Inventory.Services;

public sealed class BarcodeService(
    IDbContextFactory<AppDbContext> dbContextFactory)
{
    private const int MaximumAttempts = 128;

    public async Task<string> GenerateUniqueBarcodeAsync(
        CancellationToken cancellationToken = default)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        for (var attempt = 0; attempt < MaximumAttempts; attempt++)
        {
            var candidate = GenerateEan13();
            var exists = await dbContext.ProductBarcodes
                .IgnoreQueryFilters()
                .AnyAsync(
                    barcode => barcode.Value == candidate,
                    cancellationToken);

            if (!exists)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            "A unique barcode could not be generated after repeated attempts.");
    }

    private static string GenerateEan13()
    {
        Span<byte> randomBytes = stackalloc byte[10];
        RandomNumberGenerator.Fill(randomBytes);

        Span<char> digits = stackalloc char[13];
        digits[0] = '2';
        digits[1] = '9';

        for (var index = 0; index < randomBytes.Length; index++)
        {
            digits[index + 2] =
                (char)('0' + randomBytes[index] % 10);
        }

        var weightedSum = 0;

        for (var index = 0; index < 12; index++)
        {
            var digit = digits[index] - '0';
            weightedSum += index % 2 == 0
                ? digit
                : digit * 3;
        }

        digits[12] = (char)('0' + (10 - weightedSum % 10) % 10);
        return new string(digits);
    }
}
