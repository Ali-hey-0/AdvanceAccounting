using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.CRM.Models;

public sealed class CustomerClubCard : SyncEntity
{
    public string CustomerName { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public int LoyaltyPoints { get; set; }

    public decimal TotalSpent { get; set; }

    public CustomerTier Tier { get; set; } = CustomerTier.Bronze;
}
