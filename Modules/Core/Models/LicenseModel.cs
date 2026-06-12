using System.Text.Json.Serialization;

namespace AdvancedAccounting.Modules.Core.Models;

public sealed class LicenseModel
{
    public int Version { get; set; } = 1;

    [JsonIgnore]
    public string LicenseKey { get; set; } = string.Empty;

    public string TargetDeviceFingerprint { get; set; } =
        string.Empty;

    public LicenseType LicenseType { get; set; }

    public DateTime ExpirationDate { get; set; }
}
