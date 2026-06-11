using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Repositories;
using AdvancedAccounting.Modules.Core.Services;
using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Modules.Financial.Services;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Reports.Extensions;
using AdvancedAccounting.Modules.Reports.Models;
using AdvancedAccounting.Modules.Core.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;

namespace AdvancedAccounting.Modules.Inventory.Repositories;

public sealed class SqlitePurchaseInvoiceRepository(
    IDbContextFactory<AppDbContext> dbContextFactory,
    IAuditLogRepository auditLogRepository,
    IFiscalYearService fiscalYearService,
    IAuthenticationService authenticationService)
    : IPurchaseInvoiceRepository
{
    public async Task CreateAsync(
        PurchaseInvoice invoice,
        IReadOnlyCollection<PurchaseInvoiceItem> items,
        CancellationToken cancellationToken = default)
    {
        authenticationService.RequireManager();
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(items);
        Validate(invoice, items);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var utcNow = DateTime.UtcNow;
            var fiscalYear =
                await fiscalYearService.EnsureTransactionAllowedAsync(
                    dbContext,
                    utcNow,
                    cancellationToken);
            var warehouse = await dbContext.Warehouses
                .SingleOrDefaultAsync(
                    item => item.Id == invoice.WarehouseId,
                    cancellationToken)
                ?? throw new InvalidOperationException(
                    "The selected warehouse does not exist.");

            var productIds = items
                .Select(item => item.ProductId)
                .Distinct()
                .ToArray();
            var products = await dbContext.Products
                .Where(product => productIds.Contains(product.Id))
                .ToDictionaryAsync(
                    product => product.Id,
                    cancellationToken);

            if (products.Count != productIds.Length)
            {
                throw new InvalidOperationException(
                    "One or more purchase products no longer exist.");
            }

            var stockRows = await dbContext.WarehouseStocks
                .IgnoreQueryFilters()
                .Where(stock =>
                    stock.WarehouseId == invoice.WarehouseId &&
                    productIds.Contains(stock.ProductId))
                .ToDictionaryAsync(
                    stock => stock.ProductId,
                    cancellationToken);

            PrepareInvoice(
                invoice,
                items,
                products,
                stockRows,
                fiscalYear,
                utcNow,
                dbContext);

            dbContext.PurchaseInvoices.Add(invoice);
            var ledgerEntries = CreateLedgerEntries(invoice, utcNow);
            dbContext.GeneralLedgerEntries.AddRange(ledgerEntries);

            auditLogRepository.AddToContext(
                dbContext,
                "CREATE_PURCHASE_INVOICE",
                nameof(PurchaseInvoice),
                invoice.Id.ToString(),
                JsonSerializer.Serialize(new
                {
                    invoice.InvoiceNumber,
                    invoice.SupplierId,
                    invoice.SupplierName,
                    invoice.WarehouseId,
                    Warehouse = warehouse.Name,
                    invoice.FiscalYearId,
                    invoice.TotalAmount,
                    invoice.Discount,
                    invoice.Tax,
                    invoice.FinalAmount,
                    Items = invoice.Items.Select(item => new
                    {
                        item.ProductId,
                        item.Quantity,
                        item.UnitCost,
                        item.LineDiscount,
                        item.LineTax,
                        item.TotalLineAmount
                    })
                }));

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<PurchaseInvoice?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.PurchaseInvoices
            .AsNoTracking()
            .Include(invoice => invoice.Warehouse)
            .Include(invoice => invoice.Items)
                .ThenInclude(item => item.Product)
            .Include(invoice => invoice.GeneralLedgerEntries)
            .SingleOrDefaultAsync(
                invoice => invoice.Id == id,
                cancellationToken);
    }

    public async Task<PagedResult<PurchaseInvoice>> GetPagedAsync(
        ReportFilterParams filter,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ValidatePage(pageIndex, pageSize);
        filter ??= new ReportFilterParams();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var query = dbContext.PurchaseInvoices
            .AsNoTracking()
            .ApplyReportFilter(filter);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(invoice => invoice.Warehouse)
            .Include(invoice => invoice.Items)
                .ThenInclude(item => item.Product)
            .OrderByDescending(invoice => invoice.CreatedAt)
            .ThenByDescending(invoice => invoice.InvoiceNumber)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return PagedResult<PurchaseInvoice>.Create(
            items,
            totalCount,
            pageIndex,
            pageSize);
    }

    private static void PrepareInvoice(
        PurchaseInvoice invoice,
        IReadOnlyCollection<PurchaseInvoiceItem> items,
        IReadOnlyDictionary<Guid, Product> products,
        IDictionary<Guid, WarehouseStock> stockRows,
        FiscalYear fiscalYear,
        DateTime utcNow,
        AppDbContext dbContext)
    {
        invoice.Id = invoice.Id == Guid.Empty
            ? Guid.NewGuid()
            : invoice.Id;
        invoice.InvoiceNumber = string.IsNullOrWhiteSpace(
            invoice.InvoiceNumber)
            ? GenerateInvoiceNumber(utcNow, invoice.Id)
            : invoice.InvoiceNumber.Trim();
        invoice.SupplierName = invoice.SupplierName.Trim();
        invoice.FiscalYearId = fiscalYear.Id;
        invoice.FiscalYear = fiscalYear;
        invoice.CreatedAt = utcNow;
        invoice.UpdatedAt = utcNow;
        invoice.IsSynced = false;
        invoice.IsDeleted = false;
        invoice.Discount = Round(invoice.Discount);
        invoice.Tax = Round(invoice.Tax);
        invoice.Items.Clear();
        invoice.InventoryMovements.Clear();

        var grossTotal = 0m;
        var lineDiscountTotal = 0m;
        var lineTaxTotal = 0m;

        foreach (var item in items)
        {
            var product = products[item.ProductId];
            item.Id = item.Id == Guid.Empty
                ? Guid.NewGuid()
                : item.Id;
            item.PurchaseInvoiceId = invoice.Id;
            item.PurchaseInvoice = invoice;
            item.Product = product;
            item.UnitCost = Round(item.UnitCost);
            item.LineDiscount = Round(item.LineDiscount);
            item.LineTax = Round(item.LineTax);

            var grossLine = Round(
                item.UnitCost * Convert.ToDecimal(item.Quantity));

            if (item.LineDiscount > grossLine)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(PurchaseInvoiceItem.LineDiscount),
                    $"Line discount for '{product.Name}' exceeds its value.");
            }

            item.TotalLineAmount = Round(
                grossLine - item.LineDiscount + item.LineTax);
            item.CreatedAt = utcNow;
            item.UpdatedAt = utcNow;
            item.IsSynced = false;
            item.IsDeleted = false;
            invoice.Items.Add(item);

            if (!stockRows.TryGetValue(item.ProductId, out var stock))
            {
                stock = new WarehouseStock
                {
                    ProductId = item.ProductId,
                    WarehouseId = invoice.WarehouseId,
                    CurrentStock = 0d,
                    ReorderPoint = 0d
                };
                stockRows[item.ProductId] = stock;
                dbContext.WarehouseStocks.Add(stock);
            }
            else if (stock.IsDeleted)
            {
                stock.IsDeleted = false;
                stock.CurrentStock = 0d;
            }

            stock.CurrentStock += item.Quantity;
            product.PurchasePrice = item.UnitCost;

            if (item.RetailPriceAfterPurchase.HasValue)
            {
                if (item.RetailPriceAfterPurchase.Value < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(
                            PurchaseInvoiceItem.RetailPriceAfterPurchase));
                }

                product.RetailPrice = Round(
                    item.RetailPriceAfterPurchase.Value);
            }

            var movement = new InventoryMovement
            {
                ProductId = item.ProductId,
                Product = product,
                WarehouseId = invoice.WarehouseId,
                PurchaseInvoiceId = invoice.Id,
                PurchaseInvoice = invoice,
                MovementType = InventoryMovementType.Purchase,
                Quantity = item.Quantity,
                UnitCost = item.UnitCost,
                OccurredAt = utcNow,
                ReferenceNumber = invoice.InvoiceNumber
            };
            invoice.InventoryMovements.Add(movement);

            grossTotal += grossLine;
            lineDiscountTotal += item.LineDiscount;
            lineTaxTotal += item.LineTax;
        }

        var afterLineDiscounts = grossTotal - lineDiscountTotal;

        if (invoice.Discount > afterLineDiscounts)
        {
            throw new ArgumentOutOfRangeException(
                nameof(PurchaseInvoice.Discount),
                "Invoice discount exceeds the purchase subtotal.");
        }

        invoice.TotalAmount = Round(grossTotal);
        invoice.FinalAmount = Round(
            afterLineDiscounts -
            invoice.Discount +
            lineTaxTotal +
            invoice.Tax);
    }

    private static IReadOnlyList<GeneralLedgerEntry> CreateLedgerEntries(
        PurchaseInvoice invoice,
        DateTime utcNow)
    {
        var description =
            $"Automatic journal for purchase {invoice.InvoiceNumber}";

        return
        [
            new GeneralLedgerEntry
            {
                PurchaseInvoiceId = invoice.Id,
                PurchaseInvoice = invoice,
                FiscalYearId = invoice.FiscalYearId,
                FiscalYear = invoice.FiscalYear,
                JournalNumber = $"{invoice.InvoiceNumber}-001",
                SequenceNumber = 1,
                AccountCode = "130100",
                AccountName = "Inventory Asset",
                Category = LedgerAccountCategory.Asset,
                DebitAmount = invoice.FinalAmount,
                CreditAmount = 0m,
                TransactionDate = utcNow,
                Description = description
            },
            new GeneralLedgerEntry
            {
                PurchaseInvoiceId = invoice.Id,
                PurchaseInvoice = invoice,
                FiscalYearId = invoice.FiscalYearId,
                FiscalYear = invoice.FiscalYear,
                JournalNumber = $"{invoice.InvoiceNumber}-002",
                SequenceNumber = 2,
                AccountCode = "210100",
                AccountName = "Supplier Accounts Payable",
                Category = LedgerAccountCategory.Liability,
                DebitAmount = 0m,
                CreditAmount = invoice.FinalAmount,
                TransactionDate = utcNow,
                Description = description
            }
        ];
    }

    private static void Validate(
        PurchaseInvoice invoice,
        IReadOnlyCollection<PurchaseInvoiceItem> items)
    {
        if (invoice.SupplierId == Guid.Empty)
        {
            throw new ArgumentException(
                "Supplier ID is required.",
                nameof(PurchaseInvoice.SupplierId));
        }

        if (string.IsNullOrWhiteSpace(invoice.SupplierName))
        {
            throw new ArgumentException(
                "Supplier name is required.",
                nameof(PurchaseInvoice.SupplierName));
        }

        if (invoice.SupplierName.Trim().Length > 200)
        {
            throw new ArgumentException(
                "Supplier name cannot exceed 200 characters.",
                nameof(PurchaseInvoice.SupplierName));
        }

        if (invoice.WarehouseId == Guid.Empty)
        {
            throw new ArgumentException(
                "Destination warehouse is required.",
                nameof(PurchaseInvoice.WarehouseId));
        }

        if (invoice.Discount < 0 || invoice.Tax < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(invoice),
                "Purchase discount and tax cannot be negative.");
        }

        if (items.Count == 0)
        {
            throw new ArgumentException(
                "A purchase invoice requires at least one item.",
                nameof(items));
        }

        foreach (var item in items)
        {
            if (item.ProductId == Guid.Empty ||
                item.Quantity <= 0 ||
                double.IsNaN(item.Quantity) ||
                double.IsInfinity(item.Quantity) ||
                item.UnitCost < 0 ||
                item.LineDiscount < 0 ||
                item.LineTax < 0 ||
                item.RetailPriceAfterPurchase < 0)
            {
                throw new ArgumentException(
                    "Purchase invoice contains an invalid item.",
                    nameof(items));
            }
        }

        if (items.GroupBy(item => item.ProductId).Any(
                group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Each product can appear only once in a purchase invoice.",
                nameof(items));
        }
    }

    private static void ValidatePage(int pageIndex, int pageSize)
    {
        if (pageIndex < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (pageSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }
    }

    private static string GenerateInvoiceNumber(
        DateTime utcNow,
        Guid invoiceId)
    {
        return $"PUR-{utcNow:yyyyMMddHHmmssfff}-" +
            invoiceId.ToString("N")[..8].ToUpperInvariant();
    }

    private static decimal Round(decimal value)
    {
        return decimal.Round(
            value,
            2,
            MidpointRounding.AwayFromZero);
    }
}
