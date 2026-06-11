namespace AdvancedAccounting.Modules.Financial.Models;

public sealed record ProductSalesDto(
    Guid ProductId,
    string ProductName,
    string Sku,
    double QuantitySold,
    decimal Revenue,
    decimal NetProfit);
