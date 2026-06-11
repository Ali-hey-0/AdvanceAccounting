using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Repositories;
using AdvancedAccounting.Modules.Core.Services;
using AdvancedAccounting.Modules.CRM.Models;
using AdvancedAccounting.Modules.CRM.Services;
using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Modules.Financial.Services;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Sales.Models;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Reports.Extensions;
using AdvancedAccounting.Modules.Reports.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using System.Text.Json;

namespace AdvancedAccounting.Modules.Sales.Repositories;

public sealed class SqliteInvoiceRepository(
    IDbContextFactory<AppDbContext> dbContextFactory,
    IAuditLogRepository auditLogRepository,
    IFiscalYearService fiscalYearService,
    LoyaltyService loyaltyService,
    INotificationService notificationService,
    IAuthenticationService authenticationService)
    : IInvoiceRepository
{
    public async Task CreateInvoiceAsync(
        Invoice invoice,
        List<InvoiceItem> items)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(items);

        var invoiceItems = items.ToList();
        ValidateInvoice(invoice, invoiceItems);
        var currentUser =
            authenticationService.RequireAuthenticatedUser();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();
        await using IDbContextTransaction transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var lowStockAlerts = new List<LowStockSnapshot>();

        try
        {
            var utcNow = DateTime.UtcNow;
            var fiscalYear =
                await fiscalYearService.EnsureTransactionAllowedAsync(
                    dbContext,
                    utcNow);
            var warehouse = await dbContext.Warehouses
                .SingleOrDefaultAsync(item =>
                    item.Id == invoice.WarehouseId)
                ?? throw new InvalidOperationException(
                    "The selected warehouse does not exist.");

            var productIds = invoiceItems
                .Select(item => item.ProductId)
                .Distinct()
                .ToList();

            var products = await dbContext.Products
                .Where(product => productIds.Contains(product.Id))
                .ToDictionaryAsync(product => product.Id);

            if (products.Count != productIds.Count)
            {
                throw new InvalidOperationException(
                    "One or more selected products no longer exist.");
            }

            var stockRows = await dbContext.WarehouseStocks
                .Where(stock =>
                    stock.WarehouseId == invoice.WarehouseId &&
                    productIds.Contains(stock.ProductId))
                .ToDictionaryAsync(stock => stock.ProductId);

            lowStockAlerts = PrepareInvoice(
                invoice,
                invoiceItems,
                products,
                stockRows,
                fiscalYear,
                utcNow,
                warehouse.Name,
                currentUser.Id);

            await ApplyCustomerLoyaltyAsync(
                dbContext,
                invoice);

            dbContext.Invoices.Add(invoice);
            var ledgerEntries = CreateLedgerEntries(invoice);
            dbContext.GeneralLedgerEntries.AddRange(ledgerEntries);
            auditLogRepository.AddToContext(
                dbContext,
                "CREATE_INVOICE",
                nameof(Invoice),
                invoice.Id.ToString(),
                JsonSerializer.Serialize(new
                {
                    invoice.InvoiceNumber,
                    invoice.CustomerName,
                    invoice.WarehouseId,
                    Warehouse = warehouse.Name,
                    invoice.PriceTier,
                    invoice.PaymentType,
                    invoice.Status,
                    invoice.TotalAmount,
                    invoice.Discount,
                    invoice.TaxRate,
                    invoice.TaxAmount,
                    invoice.ShippingCost,
                    invoice.OverheadCost,
                    invoice.FinalAmount,
                    LedgerEntries = ledgerEntries.Select(entry => new
                    {
                        entry.JournalNumber,
                        entry.SequenceNumber,
                        entry.AccountCode,
                        entry.AccountName,
                        entry.DebitAmount,
                        entry.CreditAmount
                    }),
                    Items = invoice.Items.Select(item => new
                    {
                        item.ProductId,
                        item.Quantity,
                        item.UnitPrice,
                        item.PurchasePriceAtSale,
                        item.LineDiscount,
                        item.LineTax,
                        item.TotalLineAmount
                    })
                }));

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        PublishLowStockAlerts(lowStockAlerts);
    }

    public async Task<IEnumerable<Invoice>> GetAllInvoicesAsync()
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        return await dbContext.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Warehouse)
            .Include(invoice => invoice.Items)
                .ThenInclude(item => item.Product)
            .Include(invoice => invoice.GeneralLedgerEntries)
            .OrderByDescending(invoice => invoice.CreatedAt)
            .ThenByDescending(invoice => invoice.InvoiceNumber)
            .ToListAsync();
    }

    public async Task<IEnumerable<Invoice>> GetInvoicesAsync(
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

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        return await dbContext.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Warehouse)
            .Include(invoice => invoice.Items)
                .ThenInclude(item => item.Product)
            .Include(invoice => invoice.GeneralLedgerEntries)
            .Where(invoice =>
                invoice.CreatedAt >= startUtc &&
                invoice.CreatedAt < endUtc)
            .OrderByDescending(invoice => invoice.CreatedAt)
            .ThenByDescending(invoice => invoice.InvoiceNumber)
            .ToListAsync();
    }

    public async Task<Invoice?> GetInvoiceByIdAsync(Guid id)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        return await dbContext.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Warehouse)
            .Include(invoice => invoice.Items)
                .ThenInclude(item => item.Product)
            .Include(invoice => invoice.GeneralLedgerEntries)
            .SingleOrDefaultAsync(invoice => invoice.Id == id);
    }

    public async Task<PagedResult<Invoice>> GetPagedAsync(
        ReportFilterParams filter,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageIndex < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (pageSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        filter ??= new ReportFilterParams();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Invoices
            .AsNoTracking()
            .ApplyReportFilter(filter);
        var totalCount = await query.CountAsync(cancellationToken);
        var invoices = await query
            .Include(invoice => invoice.Warehouse)
            .Include(invoice => invoice.Items)
                .ThenInclude(item => item.Product)
            .OrderByDescending(invoice => invoice.CreatedAt)
            .ThenByDescending(invoice => invoice.InvoiceNumber)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return PagedResult<Invoice>.Create(
            invoices,
            totalCount,
            pageIndex,
            pageSize);
    }

    public async Task VoidInvoiceAsync(Guid id, string reason)
    {
        authenticationService.RequireManager();

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException(
                "A reason is required to void an invoice.",
                nameof(reason));
        }

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            var utcNow = DateTime.UtcNow;
            var reversalFiscalYear =
                await fiscalYearService.EnsureTransactionAllowedAsync(
                    dbContext,
                    utcNow);
            var invoice = await dbContext.Invoices
                .Include(item => item.Items)
                .Include(item => item.GeneralLedgerEntries)
                .Include(item => item.CustomerClubCard)
                .SingleOrDefaultAsync(item => item.Id == id)
                ?? throw new InvalidOperationException(
                    "The invoice no longer exists.");

            if (invoice.Status == InvoiceStatus.Voided)
            {
                await transaction.CommitAsync();
                return;
            }

            var productIds = invoice.Items
                .Select(item => item.ProductId)
                .Distinct()
                .ToList();
            var stockRows = await dbContext.WarehouseStocks
                .IgnoreQueryFilters()
                .Where(stock =>
                    stock.WarehouseId == invoice.WarehouseId &&
                    productIds.Contains(stock.ProductId))
                .ToDictionaryAsync(stock => stock.ProductId);

            foreach (var item in invoice.Items)
            {
                if (!stockRows.TryGetValue(
                        item.ProductId,
                        out var stock))
                {
                    stock = new WarehouseStock
                    {
                        ProductId = item.ProductId,
                        WarehouseId = invoice.WarehouseId,
                        CurrentStock = 0d
                    };
                    dbContext.WarehouseStocks.Add(stock);
                    stockRows[item.ProductId] = stock;
                }

                stock.IsDeleted = false;
                stock.CurrentStock += item.Quantity;

                dbContext.InventoryMovements.Add(
                    new InventoryMovement
                    {
                        ProductId = item.ProductId,
                        WarehouseId = invoice.WarehouseId,
                        InvoiceId = invoice.Id,
                        Invoice = invoice,
                        MovementType =
                            InventoryMovementType.SaleVoid,
                        Quantity = item.Quantity,
                        UnitCost = item.PurchasePriceAtSale,
                        OccurredAt = utcNow,
                        ReferenceNumber = invoice.InvoiceNumber
                    });
            }

            var previousStatus = invoice.Status;
            invoice.Status = InvoiceStatus.Voided;

            if (invoice.CustomerClubCard is not null)
            {
                loyaltyService.ReversePurchase(
                    invoice.CustomerClubCard,
                    invoice.FinalAmount);
            }

            var reversalEntries = CreateReversalLedgerEntries(
                invoice,
                reversalFiscalYear);
            dbContext.GeneralLedgerEntries.AddRange(reversalEntries);

            auditLogRepository.AddToContext(
                dbContext,
                "VOID_INVOICE",
                nameof(Invoice),
                invoice.Id.ToString(),
                JsonSerializer.Serialize(new
                {
                    invoice.InvoiceNumber,
                    invoice.WarehouseId,
                    PreviousStatus = previousStatus,
                    NewStatus = invoice.Status,
                    Reason = reason.Trim(),
                    ReversalEntries = reversalEntries.Select(entry => new
                    {
                        entry.JournalNumber,
                        entry.SequenceNumber,
                        entry.AccountCode,
                        entry.AccountName,
                        entry.DebitAmount,
                        entry.CreditAmount
                    }),
                    RestockedProducts = invoice.Items.Select(item => new
                    {
                        item.ProductId,
                        item.Quantity
                    })
                }));

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static void ValidateInvoice(
        Invoice invoice,
        IReadOnlyCollection<InvoiceItem> items)
    {
        if (string.IsNullOrWhiteSpace(invoice.CustomerName))
        {
            throw new ArgumentException(
                "Customer name is required.",
                nameof(Invoice.CustomerName));
        }

        if (invoice.CustomerName.Trim().Length > 200)
        {
            throw new ArgumentException(
                "Customer name cannot exceed 200 characters.",
                nameof(Invoice.CustomerName));
        }

        if (!string.IsNullOrWhiteSpace(invoice.CustomerPhone) &&
            invoice.CustomerPhone.Trim().Length > 32)
        {
            throw new ArgumentException(
                "Customer phone cannot exceed 32 characters.",
                nameof(Invoice.CustomerPhone));
        }

        if (invoice.WarehouseId == Guid.Empty)
        {
            throw new ArgumentException(
                "A source warehouse is required.",
                nameof(Invoice.WarehouseId));
        }

        if (!Enum.IsDefined(invoice.PriceTier))
        {
            throw new ArgumentOutOfRangeException(
                nameof(Invoice.PriceTier),
                "Price tier is invalid.");
        }

        if (!Enum.IsDefined(invoice.PaymentType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(Invoice.PaymentType),
                "Payment type is invalid.");
        }

        if (!Enum.IsDefined(invoice.Status) ||
            invoice.Status == InvoiceStatus.Voided)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Invoice.Status),
                "A new invoice must be Settled or Pending.");
        }

        if (invoice.Discount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Invoice.Discount),
                "Discount cannot be negative.");
        }

        if (invoice.TaxRate is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Invoice.TaxRate),
                "Tax rate must be between zero and 100.");
        }

        if (invoice.ShippingCost < 0 ||
            invoice.OverheadCost < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(invoice),
                "Shipping and overhead costs cannot be negative.");
        }

        if (items.Count == 0)
        {
            throw new ArgumentException(
                "An invoice must contain at least one item.",
                nameof(items));
        }

        foreach (var item in items)
        {
            ValidateInvoiceItem(item);
        }

        var duplicateProductId = items
            .GroupBy(item => item.ProductId)
            .FirstOrDefault(group => group.Count() > 1)
            ?.Key;

        if (duplicateProductId.HasValue)
        {
            throw new ArgumentException(
                $"Product {duplicateProductId.Value} appears more than once.",
                nameof(items));
        }
    }

    private static void ValidateInvoiceItem(InvoiceItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (item.ProductId == Guid.Empty)
        {
            throw new ArgumentException(
                "Product ID is required.",
                nameof(InvoiceItem.ProductId));
        }

        if (double.IsNaN(item.Quantity) ||
            double.IsInfinity(item.Quantity) ||
            item.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(InvoiceItem.Quantity),
                "Quantity must be a positive finite number.");
        }

        if (item.UnitPrice < 0 ||
            item.LineDiscount < 0 ||
            item.LineTax < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(item),
                "Price, line discount, and line tax cannot be negative.");
        }
    }

    private static List<LowStockSnapshot> PrepareInvoice(
        Invoice invoice,
        IReadOnlyCollection<InvoiceItem> items,
        IReadOnlyDictionary<Guid, Product> products,
        IReadOnlyDictionary<Guid, WarehouseStock> stockRows,
        FiscalYear fiscalYear,
        DateTime utcNow,
        string warehouseName,
        Guid createdByUserId)
    {
        if (invoice.Id == Guid.Empty)
        {
            invoice.Id = Guid.NewGuid();
        }

        invoice.InvoiceNumber = string.IsNullOrWhiteSpace(
            invoice.InvoiceNumber)
            ? GenerateInvoiceNumber(utcNow, invoice.Id)
            : invoice.InvoiceNumber.Trim();
        invoice.CustomerName = invoice.CustomerName.Trim();
        invoice.CustomerPhone = string.IsNullOrWhiteSpace(
            invoice.CustomerPhone)
            ? null
            : invoice.CustomerPhone.Trim();
        invoice.FiscalYearId = fiscalYear.Id;
        invoice.FiscalYear = fiscalYear;
        invoice.CreatedByUserId = createdByUserId;
        invoice.Discount = Round(invoice.Discount);
        invoice.TaxRate = Round(invoice.TaxRate);
        invoice.ShippingCost = Round(invoice.ShippingCost);
        invoice.OverheadCost = Round(invoice.OverheadCost);
        invoice.CreatedAt = utcNow;
        invoice.UpdatedAt = utcNow;
        invoice.IsSynced = false;
        invoice.IsDeleted = false;
        invoice.Items ??= [];
        invoice.Items.Clear();
        invoice.InventoryMovements ??= [];
        invoice.InventoryMovements.Clear();
        var lowStockAlerts = new List<LowStockSnapshot>();

        var grossSubtotal = 0m;
        var lineDiscountTotal = 0m;
        var lineTaxTotal = 0m;

        foreach (var item in items)
        {
            var product = products[item.ProductId];

            if (!stockRows.TryGetValue(
                    item.ProductId,
                    out var stock) ||
                double.IsNaN(stock.CurrentStock) ||
                double.IsInfinity(stock.CurrentStock) ||
                stock.CurrentStock < item.Quantity)
            {
                throw new InvalidOperationException(
                    $"Insufficient stock for product '{product.Name}' " +
                    "in the selected warehouse.");
            }

            if (item.Id == Guid.Empty)
            {
                item.Id = Guid.NewGuid();
            }

            var quantity = Convert.ToDecimal(item.Quantity);
            item.UnitPrice = Round(item.UnitPrice);
            var grossLineAmount = Round(item.UnitPrice * quantity);
            item.LineDiscount = Round(item.LineDiscount);
            item.LineTax = Round(item.LineTax);

            if (item.LineDiscount > grossLineAmount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(InvoiceItem.LineDiscount),
                    $"Line discount for '{product.Name}' exceeds its value.");
            }

            item.InvoiceId = invoice.Id;
            item.Invoice = invoice;
            item.Product = product;
            item.PurchasePriceAtSale = product.PurchasePrice;
            item.TotalLineAmount = Round(
                grossLineAmount -
                item.LineDiscount +
                item.LineTax);
            item.CreatedAt = utcNow;
            item.UpdatedAt = utcNow;
            item.IsSynced = false;
            item.IsDeleted = false;

            stock.CurrentStock -= item.Quantity;

            invoice.InventoryMovements.Add(
                new InventoryMovement
                {
                    ProductId = item.ProductId,
                    Product = product,
                    WarehouseId = invoice.WarehouseId,
                    InvoiceId = invoice.Id,
                    Invoice = invoice,
                    MovementType = InventoryMovementType.Sale,
                    Quantity = item.Quantity,
                    UnitCost = item.PurchasePriceAtSale,
                    OccurredAt = utcNow,
                    ReferenceNumber = invoice.InvoiceNumber
                });

            if (stock.CurrentStock <= stock.ReorderPoint)
            {
                lowStockAlerts.Add(new LowStockSnapshot(
                    product.Id,
                    product.Name,
                    stock.WarehouseId,
                    warehouseName,
                    stock.CurrentStock,
                    stock.ReorderPoint));
            }

            grossSubtotal += grossLineAmount;
            lineDiscountTotal += item.LineDiscount;
            lineTaxTotal += item.LineTax;
            invoice.Items.Add(item);
        }

        var netMerchandiseAmount =
            grossSubtotal - lineDiscountTotal;

        if (invoice.Discount > netMerchandiseAmount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Invoice.Discount),
                "Invoice discount exceeds the amount after line discounts.");
        }

        invoice.TotalAmount = Round(grossSubtotal);
        var taxableAmount =
            netMerchandiseAmount - invoice.Discount;
        invoice.TaxAmount = Round(
            taxableAmount * invoice.TaxRate / 100m);
        invoice.FinalAmount = Round(
            taxableAmount +
            lineTaxTotal +
            invoice.TaxAmount +
            invoice.ShippingCost);

        return lowStockAlerts;
    }

    private async Task ApplyCustomerLoyaltyAsync(
        AppDbContext dbContext,
        Invoice invoice)
    {
        if (string.IsNullOrWhiteSpace(invoice.CustomerPhone))
        {
            return;
        }

        var phone = invoice.CustomerPhone.Trim();
        var card = await dbContext.CustomerClubCards
            .SingleOrDefaultAsync(item =>
                item.PhoneNumber == phone);

        if (card is null)
        {
            card = new CustomerClubCard
            {
                CustomerName = invoice.CustomerName,
                PhoneNumber = phone
            };
            dbContext.CustomerClubCards.Add(card);
        }
        else
        {
            card.CustomerName = invoice.CustomerName;
        }

        loyaltyService.ApplyPurchase(card, invoice.FinalAmount);
        invoice.CustomerClubCardId = card.Id;
        invoice.CustomerClubCard = card;
    }

    private static decimal Round(decimal value)
    {
        return decimal.Round(
            value,
            2,
            MidpointRounding.AwayFromZero);
    }

    private static List<GeneralLedgerEntry> CreateLedgerEntries(
        Invoice invoice)
    {
        var (debitAccountCode, debitAccountName, debitCategory) =
            GetDebitAccount(invoice.PaymentType);
        var description =
            $"Automatic journal for invoice {invoice.InvoiceNumber}";

        var entries = new List<GeneralLedgerEntry>
        {
            CreateLedgerEntry(
                invoice,
                sequenceNumber: 1,
                accountCode: debitAccountCode,
                accountName: debitAccountName,
                category: debitCategory,
                debitAmount: invoice.FinalAmount,
                creditAmount: 0m,
                description: description,
                isReversal: false),
            CreateLedgerEntry(
                invoice,
                sequenceNumber: 2,
                accountCode: "410100",
                accountName: "Inventory Sales Revenue",
                category: LedgerAccountCategory.Revenue,
                debitAmount: 0m,
                creditAmount: invoice.FinalAmount,
                description: description,
                isReversal: false)
        };

        ValidateBalancedJournal(entries, invoice.InvoiceNumber);
        return entries;
    }

    private static List<GeneralLedgerEntry>
        CreateReversalLedgerEntries(
            Invoice invoice,
            FiscalYear fiscalYear)
    {
        if (invoice.GeneralLedgerEntries.Any(entry =>
                entry.IsReversal))
        {
            throw new InvalidOperationException(
                "The invoice already has reversal journal entries.");
        }

        var (creditAccountCode, creditAccountName, creditCategory) =
            GetDebitAccount(invoice.PaymentType);
        var description =
            $"Automatic reversal for voided invoice {invoice.InvoiceNumber}";

        var entries = new List<GeneralLedgerEntry>
        {
            CreateLedgerEntry(
                invoice,
                sequenceNumber: 3,
                accountCode: "410100",
                accountName: "Inventory Sales Revenue",
                category: LedgerAccountCategory.Revenue,
                debitAmount: invoice.FinalAmount,
                creditAmount: 0m,
                description: description,
                isReversal: true,
                fiscalYear: fiscalYear),
            CreateLedgerEntry(
                invoice,
                sequenceNumber: 4,
                accountCode: creditAccountCode,
                accountName: creditAccountName,
                category: creditCategory,
                debitAmount: 0m,
                creditAmount: invoice.FinalAmount,
                description: description,
                isReversal: true,
                fiscalYear: fiscalYear)
        };

        ValidateBalancedJournal(entries, invoice.InvoiceNumber);
        return entries;
    }

    private static GeneralLedgerEntry CreateLedgerEntry(
        Invoice invoice,
        int sequenceNumber,
        string accountCode,
        string accountName,
        LedgerAccountCategory category,
        decimal debitAmount,
        decimal creditAmount,
        string description,
        bool isReversal,
        FiscalYear? fiscalYear = null)
    {
        var utcNow = DateTime.UtcNow;

        return new GeneralLedgerEntry
        {
            InvoiceId = invoice.Id,
            Invoice = invoice,
            FiscalYearId = fiscalYear?.Id ?? invoice.FiscalYearId,
            FiscalYear = fiscalYear ?? invoice.FiscalYear,
            ContactId = invoice.CustomerClubCardId,
            JournalNumber =
                $"{invoice.InvoiceNumber}-{sequenceNumber:000}",
            SequenceNumber = sequenceNumber,
            AccountCode = accountCode,
            AccountName = accountName,
            Category = category,
            DebitAmount = Round(debitAmount),
            CreditAmount = Round(creditAmount),
            TransactionDate = utcNow,
            Description = description,
            IsReversal = isReversal,
            IsSynced = false,
            IsDeleted = false,
            CreatedAt = utcNow,
            UpdatedAt = utcNow
        };
    }

    private static (
        string AccountCode,
        string AccountName,
        LedgerAccountCategory Category) GetDebitAccount(
            PaymentType paymentType)
    {
        return paymentType switch
        {
            PaymentType.Cash =>
                ("110100", "Cash", LedgerAccountCategory.Asset),
            PaymentType.Card =>
                (
                    "110200",
                    "Bank and Card Clearing",
                    LedgerAccountCategory.Asset),
            PaymentType.Credit =>
                (
                    "120100",
                    "Customer Accounts Receivable",
                    LedgerAccountCategory.Asset),
            _ => throw new ArgumentOutOfRangeException(
                nameof(paymentType),
                paymentType,
                "Unsupported payment type.")
        };
    }

    private static void ValidateBalancedJournal(
        IReadOnlyCollection<GeneralLedgerEntry> entries,
        string invoiceNumber)
    {
        var debitTotal = Round(entries.Sum(entry =>
            entry.DebitAmount));
        var creditTotal = Round(entries.Sum(entry =>
            entry.CreditAmount));

        if (debitTotal != creditTotal)
        {
            throw new InvalidOperationException(
                $"Journal for invoice {invoiceNumber} is not balanced.");
        }
    }

    private static string GenerateInvoiceNumber(
        DateTime utcNow,
        Guid invoiceId)
    {
        var timestamp = utcNow.ToString(
            "yyyyMMddHHmmssfff",
            System.Globalization.CultureInfo.InvariantCulture);

        return $"INV-{timestamp}-" +
            invoiceId.ToString("N")[..8].ToUpperInvariant();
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

    private void PublishLowStockAlerts(
        IReadOnlyCollection<LowStockSnapshot> alerts)
    {
        foreach (var alert in alerts)
        {
            notificationService.PublishLowStock(
                alert.ProductId,
                alert.ProductName,
                alert.WarehouseId,
                alert.WarehouseName,
                alert.CurrentStock,
                alert.ReorderPoint);
        }
    }

    private sealed record LowStockSnapshot(
        Guid ProductId,
        string ProductName,
        Guid WarehouseId,
        string WarehouseName,
        double CurrentStock,
        double ReorderPoint);
}
