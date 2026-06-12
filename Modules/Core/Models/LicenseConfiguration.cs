namespace AdvancedAccounting.Modules.Core.Models;

public sealed class LicenseConfiguration
{
    public static readonly Guid SingletonId =
        Guid.Parse("7f838f30-e15f-46a9-bcf2-ffed31fd9e3b");

    public Guid Id { get; set; } = SingletonId;

    public string LicenseKey { get; set; } = string.Empty;

    public string DeviceFingerprint { get; set; } = string.Empty;

    public LicenseType LicenseType { get; set; }

    public DateTime ExpirationDate { get; set; }

    public DateTime ActivatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
