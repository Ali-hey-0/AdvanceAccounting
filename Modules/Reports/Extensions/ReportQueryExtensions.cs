using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Core.Utils;
using AdvancedAccounting.Modules.Reports.Models;
using AdvancedAccounting.Modules.Sales.Models;
using Microsoft.EntityFrameworkCore;

namespace AdvancedAccounting.Modules.Reports.Extensions;

public static class ReportQueryExtensions
{
    public static IQueryable<Invoice> ApplyReportFilter(
        this IQueryable<Invoice> query,
        ReportFilterParams filter)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(filter);

        if (filter.FromDate.HasValue)
        {
            var fromUtc = ToUtc(filter.FromDate.Value);
            query = query.Where(invoice =>
                invoice.CreatedAt >= fromUtc);
        }

        if (filter.ToDate.HasValue)
        {
            var toUtc = ToUtc(filter.ToDate.Value);
            query = query.Where(invoice =>
                invoice.CreatedAt < toUtc);
        }

        if (filter.WarehouseId.HasValue)
        {
            query = query.Where(invoice =>
                invoice.WarehouseId == filter.WarehouseId.Value);
        }

        if (filter.ContactId.HasValue)
        {
            query = query.Where(invoice =>
                invoice.CustomerClubCardId == filter.ContactId.Value);
        }

        if (filter.SalespersonId.HasValue)
        {
            query = query.Where(invoice =>
                invoice.CreatedByUserId == filter.SalespersonId.Value);
        }

        if (filter.MinAmount.HasValue)
        {
            query = query.Where(invoice =>
                invoice.FinalAmount >= filter.MinAmount.Value);
        }

        if (filter.MaxAmount.HasValue)
        {
            query = query.Where(invoice =>
                invoice.FinalAmount <= filter.MaxAmount.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
        {
            foreach (var term in FuzzySearch.Tokenize(
                         filter.SearchQuery))
            {
                var pattern = BuildLikePattern(term);
                query = query.Where(invoice =>
                    EF.Functions.Like(
                        invoice.InvoiceNumber,
                        pattern,
                        "\\") ||
                    EF.Functions.Like(
                        invoice.CustomerName,
                        pattern,
                        "\\") ||
                    (invoice.CustomerPhone != null &&
                     EF.Functions.Like(
                         invoice.CustomerPhone,
                         pattern,
                         "\\")));
            }
        }

        return query;
    }

    public static IQueryable<PurchaseInvoice> ApplyReportFilter(
        this IQueryable<PurchaseInvoice> query,
        ReportFilterParams filter)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(filter);

        if (filter.FromDate.HasValue)
        {
            var fromUtc = ToUtc(filter.FromDate.Value);
            query = query.Where(invoice =>
                invoice.CreatedAt >= fromUtc);
        }

        if (filter.ToDate.HasValue)
        {
            var toUtc = ToUtc(filter.ToDate.Value);
            query = query.Where(invoice =>
                invoice.CreatedAt < toUtc);
        }

        if (filter.WarehouseId.HasValue)
        {
            query = query.Where(invoice =>
                invoice.WarehouseId == filter.WarehouseId.Value);
        }

        if (filter.ContactId.HasValue)
        {
            query = query.Where(invoice =>
                invoice.SupplierId == filter.ContactId.Value);
        }

        if (filter.MinAmount.HasValue)
        {
            query = query.Where(invoice =>
                invoice.FinalAmount >= filter.MinAmount.Value);
        }

        if (filter.MaxAmount.HasValue)
        {
            query = query.Where(invoice =>
                invoice.FinalAmount <= filter.MaxAmount.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
        {
            foreach (var term in FuzzySearch.Tokenize(
                         filter.SearchQuery))
            {
                var pattern = BuildLikePattern(term);
                query = query.Where(invoice =>
                    EF.Functions.Like(
                        invoice.InvoiceNumber,
                        pattern,
                        "\\") ||
                    EF.Functions.Like(
                        invoice.SupplierName,
                        pattern,
                        "\\"));
            }
        }

        return query;
    }

    public static IQueryable<GeneralLedgerEntry> ApplyReportFilter(
        this IQueryable<GeneralLedgerEntry> query,
        ReportFilterParams filter)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(filter);

        if (filter.FromDate.HasValue)
        {
            var fromUtc = ToUtc(filter.FromDate.Value);
            query = query.Where(entry =>
                entry.TransactionDate >= fromUtc);
        }

        if (filter.ToDate.HasValue)
        {
            var toUtc = ToUtc(filter.ToDate.Value);
            query = query.Where(entry =>
                entry.TransactionDate < toUtc);
        }

        if (filter.ContactId.HasValue)
        {
            query = query.Where(entry =>
                entry.ContactId == filter.ContactId.Value);
        }

        if (filter.MinAmount.HasValue)
        {
            query = query.Where(entry =>
                entry.DebitAmount + entry.CreditAmount >=
                filter.MinAmount.Value);
        }

        if (filter.MaxAmount.HasValue)
        {
            query = query.Where(entry =>
                entry.DebitAmount + entry.CreditAmount <=
                filter.MaxAmount.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
        {
            foreach (var term in FuzzySearch.Tokenize(
                         filter.SearchQuery))
            {
                var pattern = BuildLikePattern(term);
                query = query.Where(entry =>
                    EF.Functions.Like(
                        entry.JournalNumber,
                        pattern,
                        "\\") ||
                    EF.Functions.Like(
                        entry.AccountCode,
                        pattern,
                        "\\") ||
                    EF.Functions.Like(
                        entry.AccountName,
                        pattern,
                        "\\") ||
                    EF.Functions.Like(
                        entry.Description,
                        pattern,
                        "\\"));
            }
        }

        return query;
    }

    public static IQueryable<InventoryMovement> ApplyReportFilter(
        this IQueryable<InventoryMovement> query,
        ReportFilterParams filter)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(filter);

        if (filter.FromDate.HasValue)
        {
            var fromUtc = ToUtc(filter.FromDate.Value);
            query = query.Where(movement =>
                movement.OccurredAt >= fromUtc);
        }

        if (filter.ToDate.HasValue)
        {
            var toUtc = ToUtc(filter.ToDate.Value);
            query = query.Where(movement =>
                movement.OccurredAt < toUtc);
        }

        if (filter.WarehouseId.HasValue)
        {
            query = query.Where(movement =>
                movement.WarehouseId == filter.WarehouseId.Value);
        }

        if (filter.MinAmount.HasValue)
        {
            var minimum = Convert.ToDouble(filter.MinAmount.Value);
            query = query.Where(movement =>
                Convert.ToDouble(movement.UnitCost) *
                movement.Quantity >= minimum);
        }

        if (filter.MaxAmount.HasValue)
        {
            var maximum = Convert.ToDouble(filter.MaxAmount.Value);
            query = query.Where(movement =>
                Convert.ToDouble(movement.UnitCost) *
                movement.Quantity <= maximum);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
        {
            foreach (var term in FuzzySearch.Tokenize(
                         filter.SearchQuery))
            {
                var pattern = BuildLikePattern(term);
                query = query.Where(movement =>
                    EF.Functions.Like(
                        movement.ReferenceNumber,
                        pattern,
                        "\\") ||
                    EF.Functions.Like(
                        movement.Product.Name,
                        pattern,
                        "\\") ||
                    EF.Functions.Like(
                        movement.Product.Sku,
                        pattern,
                        "\\"));
            }
        }

        return query;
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

    private static string BuildLikePattern(string term)
    {
        var escapedTerm = term
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

        return $"%{escapedTerm}%";
    }
}
