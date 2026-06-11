namespace AdvancedAccounting.Modules.Core.Services;

public interface IShareService
{
    Task SharePdfAsync(
        byte[] pdfBytes,
        string fileName,
        string title,
        CancellationToken cancellationToken = default);

    Task ShareCsvAsync(
        byte[] csvBytes,
        string fileName,
        string title,
        CancellationToken cancellationToken = default);

    Task ShareDocumentAsync(
        byte[] content,
        string fileName,
        string title,
        CancellationToken cancellationToken = default);
}
