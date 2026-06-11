using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class ShareService(IShare share) : IShareService
{
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    public Task SharePdfAsync(
        byte[] pdfBytes,
        string fileName,
        string title,
        CancellationToken cancellationToken = default)
    {
        return ShareDocumentAsync(
            pdfBytes,
            EnsureExtension(fileName, ".pdf"),
            title,
            cancellationToken);
    }

    public Task ShareCsvAsync(
        byte[] csvBytes,
        string fileName,
        string title,
        CancellationToken cancellationToken = default)
    {
        return ShareDocumentAsync(
            csvBytes,
            EnsureExtension(fileName, ".csv"),
            title,
            cancellationToken);
    }

    public async Task ShareDocumentAsync(
        byte[] content,
        string fileName,
        string title,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (content.Length == 0)
        {
            throw new ArgumentException(
                "Shared document cannot be empty.",
                nameof(content));
        }

        var safeFileName = SanitizeFileName(fileName);
        var shareDirectory = Path.Combine(
            FileSystem.CacheDirectory,
            "shared-documents");
        Directory.CreateDirectory(shareDirectory);
        var filePath = Path.Combine(
            shareDirectory,
            $"{DateTime.UtcNow:yyyyMMddHHmmssfff}-{safeFileName}");

        await _fileLock.WaitAsync(cancellationToken);

        try
        {
            CleanupOldFiles(shareDirectory);
            await File.WriteAllBytesAsync(
                filePath,
                content,
                cancellationToken);
        }
        finally
        {
            _fileLock.Release();
        }

        await MainThread.InvokeOnMainThreadAsync(() =>
            share.RequestAsync(new ShareFileRequest
            {
                Title = string.IsNullOrWhiteSpace(title)
                    ? safeFileName
                    : title.Trim(),
                File = new ShareFile(filePath)
            }));
    }

    private static void CleanupOldFiles(string directory)
    {
        var cutoff = DateTime.UtcNow.AddDays(-2);

        foreach (var filePath in Directory.EnumerateFiles(directory))
        {
            try
            {
                if (File.GetLastWriteTimeUtc(filePath) < cutoff)
                {
                    File.Delete(filePath);
                }
            }
            catch
            {
                // Cache cleanup must not block a new share request.
            }
        }
    }

    private static string EnsureExtension(
        string fileName,
        string extension)
    {
        return fileName.EndsWith(
            extension,
            StringComparison.OrdinalIgnoreCase)
            ? fileName
            : fileName + extension;
    }

    private static string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException(
                "A document file name is required.",
                nameof(fileName));
        }

        var invalidCharacters = Path.GetInvalidFileNameChars();
        var sanitized = new string(fileName
            .Trim()
            .Select(character =>
                invalidCharacters.Contains(character)
                    ? '_'
                    : character)
            .ToArray());

        return string.IsNullOrWhiteSpace(sanitized)
            ? "document.bin"
            : sanitized;
    }
}
