using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Modules.Sales.Models;
using Microsoft.EntityFrameworkCore;

namespace AdvancedAccounting.Modules.Financial.Repositories;

public sealed class SqliteFinancialRepository(
    IDbContextFactory<AppDbContext> dbContextFactory)
    : IFinancialRepository
{
    public async Task<decimal> GetTotalSalesAsync(
        DateTime startDate,
        DateTime endDate)
    {
        var (startUtc, endUtc) = NormalizeRange(startDate, endDate);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        var finalAmounts = await dbContext.Invoices
            .AsNoTracking()
            .Where(invoice =>
                invoice.Status != InvoiceStatus.Voided &&
                invoice.CreatedAt >= startUtc &&
                invoice.CreatedAt < endUtc)
            .Select(invoice => invoice.FinalAmount)
            .ToListAsync();

        return finalAmounts.Sum();
    }

    public async Task<decimal> GetNetProfitAsync(
        DateTime startDate,
        DateTime endDate)
    {
        var (startUtc, endUtc) = NormalizeRange(startDate, endDate);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        var invoices = await dbContext.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Items)
            .Where(invoice =>
                invoice.Status != InvoiceStatus.Voided &&
                invoice.CreatedAt >= startUtc &&
                invoice.CreatedAt < endUtc)
            .ToListAsync();

        return CalculateNetProfit(invoices);
    }

    public async Task<decimal> GetTotalDiscountsAsync(
        DateTime startDate,
        DateTime endDate)
    {
        var (startUtc, endUtc) = NormalizeRange(startDate, endDate);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        var invoices = await dbContext.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Items)
            .Where(invoice =>
                invoice.Status != InvoiceStatus.Voided &&
                invoice.CreatedAt >= startUtc &&
                invoice.CreatedAt < endUtc)
            .ToListAsync();

        return decimal.Round(
            invoices.Sum(invoice =>
                invoice.Discount +
                invoice.Items.Sum(item => item.LineDiscount)),
            2,
            MidpointRounding.AwayFromZero);
    }

    public async Task<Dictionary<string, decimal>>
        GetDailyDashboardStatsAsync()
    {
        var localStart = DateTime.Today;
        var startUtc = localStart.ToUniversalTime();
        var endUtc = localStart.AddDays(1).ToUniversalTime();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        var todayInvoices = await dbContext.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Items)
            .Where(invoice =>
                invoice.Status != InvoiceStatus.Voided &&
                invoice.CreatedAt >= startUtc &&
                invoice.CreatedAt < endUtc)
            .ToListAsync();

        var revenueRows = await dbContext.Invoices
            .AsNoTracking()
            .Where(invoice =>
                invoice.Status != InvoiceStatus.Voided)
            .Select(invoice => new
            {
                invoice.FinalAmount,
                invoice.PaymentType
            })
            .ToListAsync();

        var todaySales = todayInvoices.Sum(
            invoice => invoice.FinalAmount);
        var todayProfit = CalculateNetProfit(todayInvoices);
        var totalRevenue = revenueRows.Sum(
            invoice => invoice.FinalAmount);
        var totalCash = revenueRows
            .Where(invoice =>
                invoice.PaymentType == PaymentType.Cash)
            .Sum(invoice => invoice.FinalAmount);
        var totalCard = revenueRows
            .Where(invoice =>
                invoice.PaymentType == PaymentType.Card)
            .Sum(invoice => invoice.FinalAmount);
        var totalCredit = revenueRows
            .Where(invoice =>
                invoice.PaymentType == PaymentType.Credit)
            .Sum(invoice => invoice.FinalAmount);

        return new Dictionary<string, decimal>
        {
            ["Today's Sales"] = todaySales,
            ["Today's Profit"] = todayProfit,
            ["Total Revenue"] = totalRevenue,
            ["Total Cash"] = totalCash,
            ["Total Card"] = totalCard,
            ["Total Credit"] = totalCredit
        };
    }

    public async Task<IReadOnlyList<DailyFinancialTrendPoint>>
        GetDailyFinancialTrendAsync(
            DateTime startDate,
            DateTime endDate)
    {
        var localStart = AsLocalDate(startDate);
        var localEnd = AsLocalDate(endDate);

        if (localEnd <= localStart)
        {
            throw new ArgumentException(
                "The end date must be later than the start date.",
                nameof(endDate));
        }

        var (startUtc, endUtc) = NormalizeRange(
            localStart,
            localEnd);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        var invoices = await dbContext.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Items)
            .Where(invoice =>
                invoice.Status != InvoiceStatus.Voided &&
                invoice.CreatedAt >= startUtc &&
                invoice.CreatedAt < endUtc)
            .ToListAsync();

        var dailyInvoices = invoices
            .GroupBy(invoice => invoice.CreatedAt.ToLocalTime().Date)
            .ToDictionary(
                group => group.Key,
                group => group.ToList());

        var points = new List<DailyFinancialTrendPoint>();

        for (var date = localStart; date < localEnd; date = date.AddDays(1))
        {
            if (!dailyInvoices.TryGetValue(date, out var dayInvoices))
            {
                points.Add(new DailyFinancialTrendPoint(
                    date,
                    0m,
                    0m));
                continue;
            }

            points.Add(new DailyFinancialTrendPoint(
                date,
                decimal.Round(
                    dayInvoices.Sum(invoice => invoice.FinalAmount),
                    2,
                    MidpointRounding.AwayFromZero),
                CalculateNetProfit(dayInvoices)));
        }

        return points;
    }

    public async Task<IEnumerable<ProductSalesDto>>
        GetTopSellingProductsAsync(int count)
    {
        if (count <= 0)
        {
            return [];
        }

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        var invoices = await dbContext.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Items)
            .Where(invoice =>
                invoice.Status != InvoiceStatus.Voided)
            .ToListAsync();

        var productIds = invoices
            .SelectMany(invoice => invoice.Items)
            .Select(item => item.ProductId)
            .Distinct()
            .ToList();

        var products = await dbContext.Products
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .Select(product => new
            {
                product.Id,
                product.Name,
                product.Sku
            })
            .ToDictionaryAsync(product => product.Id);

        var sales = new Dictionary<Guid, ProductSalesAccumulator>();

        foreach (var invoice in invoices)
        {
            var invoiceSubtotal = invoice.Items.Sum(
                item =>
                    Convert.ToDecimal(item.Quantity) *
                    item.UnitPrice -
                    item.LineDiscount);

            foreach (var item in invoice.Items)
            {
                if (!sales.TryGetValue(
                        item.ProductId,
                        out var accumulator))
                {
                    var product = products.GetValueOrDefault(item.ProductId);
                    accumulator = new ProductSalesAccumulator(
                        item.ProductId,
                        product?.Name ?? "Deleted product",
                        product?.Sku ?? "-");
                    sales[item.ProductId] = accumulator;
                }

                var quantity = Convert.ToDecimal(item.Quantity);
                var netLineRevenue =
                    quantity * item.UnitPrice -
                    item.LineDiscount;
                var allocationRatio = invoiceSubtotal <= 0m
                    ? 0m
                    : netLineRevenue / invoiceSubtotal;
                var grossMargin =
                    quantity *
                    (item.UnitPrice - item.PurchasePriceAtSale) -
                    item.LineDiscount;
                var allocatedAdjustments =
                    (-invoice.Discount +
                     invoice.ShippingCost -
                     invoice.OverheadCost) *
                    allocationRatio;

                accumulator.QuantitySold += item.Quantity;
                accumulator.Revenue += netLineRevenue;
                accumulator.NetProfit +=
                    grossMargin + allocatedAdjustments;
            }
        }

        return sales.Values
            .OrderByDescending(item => item.QuantitySold)
            .ThenByDescending(item => item.NetProfit)
            .Take(Math.Min(count, 100))
            .Select(item => new ProductSalesDto(
                item.ProductId,
                item.ProductName,
                item.Sku,
                item.QuantitySold,
                decimal.Round(
                    item.Revenue,
                    2,
                    MidpointRounding.AwayFromZero),
                decimal.Round(
                    item.NetProfit,
                    2,
                    MidpointRounding.AwayFromZero)))
            .ToList();
    }

    public async Task<IEnumerable<Cheque>> GetUpcomingChequesAsync(
        int daysAhead)
    {
        if (daysAhead is < 0 or > 3650)
        {
            throw new ArgumentOutOfRangeException(
                nameof(daysAhead),
                "Days ahead must be between zero and 3650.");
        }

        var localStart = DateTime.Today;
        var startUtc = localStart.ToUniversalTime();
        var endUtc = localStart
            .AddDays(daysAhead + 1)
            .ToUniversalTime();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        return await dbContext.Cheques
            .AsNoTracking()
            .Where(cheque =>
                cheque.Status == ChequeStatus.Registered &&
                cheque.DueDate >= startUtc &&
                cheque.DueDate < endUtc)
            .OrderBy(cheque => cheque.DueDate)
            .ThenBy(cheque => cheque.ChequeNumber)
            .ToListAsync();
    }

    private static decimal CalculateNetProfit(
        IEnumerable<Invoice> invoices)
    {
        var netProfit = 0m;

        foreach (var invoice in invoices)
        {
            var grossProfit = invoice.Items.Sum(item =>
                decimal.Round(
                    Convert.ToDecimal(item.Quantity) *
                    (item.UnitPrice - item.PurchasePriceAtSale) -
                    item.LineDiscount,
                    2,
                    MidpointRounding.AwayFromZero));

            netProfit +=
                grossProfit -
                invoice.Discount +
                invoice.ShippingCost -
                invoice.OverheadCost;
        }

        return decimal.Round(
            netProfit,
            2,
            MidpointRounding.AwayFromZero);
    }

    private static (DateTime StartUtc, DateTime EndUtc) NormalizeRange(
        DateTime startDate,
        DateTime endDate)
    {
        var startUtc = ToUtc(startDate);
        var endUtc = ToUtc(endDate);

        if (endUtc <= startUtc)
        {
            throw new ArgumentException(
                "The end date must be later than the start date.",
                nameof(endDate));
        }

        return (startUtc, endUtc);
    }

    private static DateTime ToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(
                value,
                DateTimeKind.Local).ToUniversalTime()
        };
    }

    private static DateTime AsLocalDate(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value.ToLocalTime().Date,
            _ => value.Date
        };
    }

    private sealed class ProductSalesAccumulator(
        Guid productId,
        string productName,
        string sku)
    {
        public Guid ProductId { get; } = productId;

        public string ProductName { get; } = productName;

        public string Sku { get; } = sku;

        public double QuantitySold { get; set; }

        public decimal Revenue { get; set; }

        public decimal NetProfit { get; set; }
    }
}
