using AdvancedAccounting.Modules.CRM.Models;

namespace AdvancedAccounting.Modules.CRM.Services;

public sealed class LoyaltyService
{
    private const decimal AmountPerPoint = 100m;
    private const int SilverThreshold = 500;
    private const int GoldThreshold = 2000;

    public int CalculateEarnedPoints(decimal finalAmount)
    {
        if (finalAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(finalAmount));
        }

        return decimal.ToInt32(
            decimal.Floor(finalAmount / AmountPerPoint));
    }

    public CustomerTier CalculateTier(int loyaltyPoints)
    {
        if (loyaltyPoints < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(loyaltyPoints));
        }

        return loyaltyPoints >= GoldThreshold
            ? CustomerTier.Gold
            : loyaltyPoints >= SilverThreshold
                ? CustomerTier.Silver
                : CustomerTier.Bronze;
    }

    public void ApplyPurchase(
        CustomerClubCard card,
        decimal finalAmount)
    {
        ArgumentNullException.ThrowIfNull(card);

        card.TotalSpent = decimal.Round(
            card.TotalSpent + finalAmount,
            2,
            MidpointRounding.AwayFromZero);
        card.LoyaltyPoints += CalculateEarnedPoints(finalAmount);
        card.Tier = CalculateTier(card.LoyaltyPoints);
    }

    public void ReversePurchase(
        CustomerClubCard card,
        decimal finalAmount)
    {
        ArgumentNullException.ThrowIfNull(card);

        card.TotalSpent = Math.Max(
            0m,
            decimal.Round(
                card.TotalSpent - finalAmount,
                2,
                MidpointRounding.AwayFromZero));
        card.LoyaltyPoints = Math.Max(
            0,
            card.LoyaltyPoints -
            CalculateEarnedPoints(finalAmount));
        card.Tier = CalculateTier(card.LoyaltyPoints);
    }
}
