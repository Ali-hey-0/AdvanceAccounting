using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Sales.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AdvancedAccounting.Modules.Core.Data;

public static class DatabaseSeeder
{
    public const string QaSeedEnvironmentVariable =
        "ADVANCED_ACCOUNTING_ENABLE_QA_SEED";
    private const int SalesInvoiceCount = 48;
    private const int PurchaseInvoiceCount = 12;
    private const decimal MinimumTransactionAmount = 50_000m;
    private const decimal MaximumTransactionAmount = 120_000_000m;
    private const string AdminPasswordHash =
        "PBKDF2-SHA256$210000$jy8abVx7STCh5NbI8LKklw==$" +
        "KW8nHZmpPDy8oiCuKxzODdYTHvXaNQsQGoHgdN1RUMc=";
    private const string SellerPasswordHash =
        "PBKDF2-SHA256$210000$FMnnok2GS4O4kfAS5KPGXQ==$" +
        "TzD+4tUWAAgbFFU5RC7jp0piH/iYM7OrdHUj6HyTQIA=";

    private static readonly Guid AdminUserId =
        Guid.Parse("a1000000-0000-4000-8000-000000000001");
    private static readonly Guid SellerUserId =
        Guid.Parse("a1000000-0000-4000-8000-000000000002");
    private static readonly Guid BranchWarehouseId =
        Guid.Parse("b2000000-0000-4000-8000-000000000001");
    private static readonly Guid ReserveWarehouseId =
        Guid.Parse("b2000000-0000-4000-8000-000000000002");
    private static readonly Guid FiscalYear2026Id =
        Guid.Parse("c3000000-0000-4000-8000-000000000001");
    private static readonly DateTime SeedCreatedAtUtc =
        new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime HistoryStartUtc =
        new(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime HistoryEndUtc =
        new(2026, 6, 10, 18, 0, 0, DateTimeKind.Utc);

    private static readonly string[] CustomerNames =
    [
        "Atlas Retail Group",
        "Negin Trading",
        "Arman Technology",
        "Mitra Office Systems",
        "Pars Distribution",
        "Sina Industrial Supply",
        "Aftab Market",
        "Darya Commerce",
        "Orion Service Center",
        "Kara Store"
    ];

    private static readonly string[] SupplierNames =
    [
        "Nova Wholesale",
        "Central Equipment Supply",
        "Pioneer Distribution",
        "Metro Industrial Goods",
        "Vertex Office Systems",
        "Prime Technology Import"
    ];

    public static Task SeedDatabaseAsync(AppDbContext context)
    {
        return SeedDatabaseAsync(context, CancellationToken.None);
    }

    public static bool IsQaSeedingEnabled()
    {
        return bool.TryParse(
                   Environment.GetEnvironmentVariable(
                       QaSeedEnvironmentVariable),
                   out var isEnabled) &&
               isEnabled;
    }

    public static async Task SeedDatabaseAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        await using var transaction =
            await context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var hasProducts = await context.Products
                .IgnoreQueryFilters()
                .AnyAsync(cancellationToken);

            if (hasProducts)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            var users = await EnsureUsersAsync(
                context,
                cancellationToken);
            var warehouses = await EnsureWarehousesAsync(
                context,
                cancellationToken);
            var fiscalYear = await EnsureFiscalYearAsync(
                context,
                cancellationToken);
            var products = CreateProducts(warehouses);
            var salesInvoices = CreateSalesInvoices(
                products,
                warehouses[Warehouse.DefaultWarehouseId],
                fiscalYear,
                users.Admin,
                users.Seller);
            var purchaseInvoices = CreatePurchaseInvoices(
                products,
                warehouses[Warehouse.DefaultWarehouseId],
                fiscalYear);
            var openingMovements = CreateOpeningAndReconciliationMovements(
                products,
                salesInvoices,
                purchaseInvoices);
            var attendanceLogs = CreateAttendanceLogs(
                users.Admin,
                users.Seller);

            ValidateSeedGraph(
                products,
                salesInvoices,
                purchaseInvoices,
                users.Seller.Id);

            context.Products.AddRange(products);
            context.Invoices.AddRange(salesInvoices);
            context.PurchaseInvoices.AddRange(purchaseInvoices);
            context.InventoryMovements.AddRange(openingMovements);
            context.AttendanceLogs.AddRange(attendanceLogs);

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task<SeedUsers> EnsureUsersAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        var existingUsers = await context.AppUsers
            .IgnoreQueryFilters()
            .Where(user =>
                user.Username == "admin" ||
                user.Username == "seller1")
            .ToListAsync(cancellationToken);

        var admin = existingUsers.SingleOrDefault(user =>
            user.Username.Equals(
                "admin",
                StringComparison.OrdinalIgnoreCase));

        if (admin is null)
        {
            admin = new AppUser
            {
                Id = AdminUserId,
                Username = "admin",
                FullName = "Ali (System Administrator)",
                Email = "admin@advancedaccounting.local",
                PasswordHash = AdminPasswordHash,
                Role = UserRole.Administrator,
                IsActive = true,
                CreatedAt = SeedCreatedAtUtc,
                UpdatedAt = SeedCreatedAtUtc
            };
            context.AppUsers.Add(admin);
        }
        else if (admin.Role == UserRole.SalesManager)
        {
            admin.Role = UserRole.Administrator;
            admin.UpdatedAt = DateTime.UtcNow;
            admin.IsSynced = false;
        }

        var seller = existingUsers.SingleOrDefault(user =>
            user.Username.Equals(
                "seller1",
                StringComparison.OrdinalIgnoreCase));

        if (seller is null)
        {
            seller = new AppUser
            {
                Id = SellerUserId,
                Username = "seller1",
                FullName = "Reza (Sales Operator)",
                Email = "seller1@advancedaccounting.local",
                PasswordHash = SellerPasswordHash,
                Role = UserRole.Salesperson,
                IsActive = true,
                CreatedAt = SeedCreatedAtUtc,
                UpdatedAt = SeedCreatedAtUtc
            };
            context.AppUsers.Add(seller);
        }

        return new SeedUsers(admin, seller);
    }

    private static async Task<IReadOnlyDictionary<Guid, Warehouse>>
        EnsureWarehousesAsync(
            AppDbContext context,
            CancellationToken cancellationToken)
    {
        var warehouseIds = new[]
        {
            Warehouse.DefaultWarehouseId,
            BranchWarehouseId,
            ReserveWarehouseId
        };
        var warehouses = await context.Warehouses
            .IgnoreQueryFilters()
            .Where(warehouse => warehouseIds.Contains(warehouse.Id))
            .ToDictionaryAsync(
                warehouse => warehouse.Id,
                cancellationToken);

        EnsureWarehouse(
            context,
            warehouses,
            Warehouse.DefaultWarehouseId,
            "Main Warehouse / انبار مرکزی",
            "MAIN");
        EnsureWarehouse(
            context,
            warehouses,
            BranchWarehouseId,
            "Retail Branch Warehouse",
            "BRANCH-01");
        EnsureWarehouse(
            context,
            warehouses,
            ReserveWarehouseId,
            "Industrial Reserve Warehouse",
            "RESERVE-01");

        return warehouses;
    }

    private static void EnsureWarehouse(
        AppDbContext context,
        IDictionary<Guid, Warehouse> warehouses,
        Guid id,
        string name,
        string code)
    {
        if (warehouses.ContainsKey(id))
        {
            return;
        }

        var warehouse = new Warehouse
        {
            Id = id,
            Name = name,
            Code = code,
            CreatedAt = SeedCreatedAtUtc,
            UpdatedAt = SeedCreatedAtUtc
        };
        warehouses[id] = warehouse;
        context.Warehouses.Add(warehouse);
    }

    private static async Task<FiscalYear> EnsureFiscalYearAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        var startDate = new DateTime(
            2026,
            1,
            1,
            0,
            0,
            0,
            DateTimeKind.Utc);
        var endDate = new DateTime(
            2026,
            12,
            31,
            23,
            59,
            59,
            999,
            DateTimeKind.Utc);
        var fiscalYear = await context.FiscalYears
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                year =>
                    startDate >= year.StartDate &&
                    endDate <= year.EndDate,
                cancellationToken);

        if (fiscalYear is not null)
        {
            return fiscalYear;
        }

        fiscalYear = new FiscalYear
        {
            Id = FiscalYear2026Id,
            YearName = "2026",
            StartDate = startDate,
            EndDate = endDate,
            IsClosed = false,
            CreatedAt = SeedCreatedAtUtc,
            UpdatedAt = SeedCreatedAtUtc
        };
        context.FiscalYears.Add(fiscalYear);
        return fiscalYear;
    }

    private static List<Product> CreateProducts(
        IReadOnlyDictionary<Guid, Warehouse> warehouses)
    {
        var definitions = GetProductDefinitions();
        var products = new List<Product>(definitions.Count);

        for (var index = 0; index < definitions.Count; index++)
        {
            var definition = definitions[index];
            var product = new Product
            {
                Id = definition.Id,
                Name = definition.Name,
                Sku = definition.Sku,
                Description = definition.Description,
                Category = definition.Category,
                ImagePath = definition.ImagePath,
                PurchasePrice = definition.PurchasePrice,
                RetailPrice = ApplyMarkup(
                    definition.PurchasePrice,
                    25m),
                WholesalePrice = ApplyMarkup(
                    definition.PurchasePrice,
                    15m),
                PartnerPrice = ApplyMarkup(
                    definition.PurchasePrice,
                    10m),
                Unit = definition.Unit,
                IsActive = true,
                CreatedAt = SeedCreatedAtUtc,
                UpdatedAt = SeedCreatedAtUtc
            };

            product.Barcodes =
            [
                CreateBarcode(
                    product,
                    definition.PrimaryBarcode),
                CreateBarcode(
                    product,
                    $"QA-2026-ITEM-{index + 1:00}")
            ];
            product.WarehouseStocks.Add(CreateStock(
                product,
                warehouses[Warehouse.DefaultWarehouseId],
                definition.MainStock,
                definition.ReorderPoint));

            if (index < 8)
            {
                product.WarehouseStocks.Add(CreateStock(
                    product,
                    warehouses[BranchWarehouseId],
                    12d + index * 2d,
                    4d));
            }

            if (definition.Category is "Power" or "Industrial" or "Security")
            {
                product.WarehouseStocks.Add(CreateStock(
                    product,
                    warehouses[ReserveWarehouseId],
                    8d + index,
                    3d));
            }

            products.Add(product);
        }

        return products;
    }

    private static ProductBarcode CreateBarcode(
        Product product,
        string value)
    {
        return new ProductBarcode
        {
            ProductId = product.Id,
            Product = product,
            Value = value,
            CreatedAt = SeedCreatedAtUtc,
            UpdatedAt = SeedCreatedAtUtc
        };
    }

    private static WarehouseStock CreateStock(
        Product product,
        Warehouse warehouse,
        double currentStock,
        double reorderPoint)
    {
        return new WarehouseStock
        {
            ProductId = product.Id,
            Product = product,
            WarehouseId = warehouse.Id,
            Warehouse = warehouse,
            CurrentStock = currentStock,
            ReorderPoint = reorderPoint,
            CreatedAt = SeedCreatedAtUtc,
            UpdatedAt = SeedCreatedAtUtc
        };
    }

    private static List<Invoice> CreateSalesInvoices(
        IReadOnlyList<Product> products,
        Warehouse warehouse,
        FiscalYear fiscalYear,
        AppUser admin,
        AppUser seller)
    {
        var invoices = new List<Invoice>(SalesInvoiceCount);

        for (var index = 0; index < SalesInvoiceCount; index++)
        {
            var transactionDate = InterpolateUtc(
                HistoryStartUtc,
                HistoryEndUtc,
                index,
                SalesInvoiceCount);
            var invoiceNumber = $"SEED-S-2026-{index + 1:0000}";
            var priceTier = index == SalesInvoiceCount - 1
                ? PriceTier.Retail
                : (PriceTier)(index % 3 + 1);
            var items = index switch
            {
                0 => CreateMinimumSalesItems(
                    products,
                    transactionDate),
                SalesInvoiceCount - 1 => CreateMaximumSalesItems(
                    products,
                    transactionDate),
                _ => CreateRegularSalesItems(
                    products,
                    index,
                    transactionDate,
                    priceTier)
            };
            var grossTotal = Round(items.Sum(item =>
                Convert.ToDecimal(item.Quantity) *
                item.UnitPrice));
            var lineDiscounts = items.Sum(item => item.LineDiscount);
            var lineTaxes = items.Sum(item => item.LineTax);
            var afterLineDiscounts = grossTotal - lineDiscounts;
            var invoiceDiscount =
                index is 0 or SalesInvoiceCount - 1
                    ? 0m
                    : index % 6 == 0
                        ? Round(afterLineDiscounts * 0.015m)
                        : 0m;
            var taxRate =
                index is 0 or SalesInvoiceCount - 1
                    ? 0m
                    : index % 4 == 0
                        ? 9m
                        : index % 7 == 0
                            ? 5m
                            : 0m;
            var taxableAmount =
                afterLineDiscounts - invoiceDiscount;
            var taxAmount = Round(taxableAmount * taxRate / 100m);
            var shippingCost =
                index is 0 or SalesInvoiceCount - 1
                    ? 0m
                    : index % 8 == 0
                        ? 150_000m
                        : 0m;
            var overheadCost = index % 9 == 0
                ? 85_000m
                : 0m;
            var finalAmount = Round(
                taxableAmount +
                lineTaxes +
                taxAmount +
                shippingCost);
            var createdBy = index % 2 == 0
                ? seller
                : admin;
            var invoice = new Invoice
            {
                InvoiceNumber = invoiceNumber,
                CustomerName =
                    CustomerNames[index % CustomerNames.Length],
                CustomerPhone = index % 3 == 0
                    ? null
                    : $"+98-21-555-{1000 + index:0000}",
                FiscalYearId = fiscalYear.Id,
                FiscalYear = fiscalYear,
                CreatedByUserId = createdBy.Id,
                CreatedByUser = createdBy,
                WarehouseId = warehouse.Id,
                Warehouse = warehouse,
                TotalAmount = grossTotal,
                Discount = invoiceDiscount,
                TaxRate = taxRate,
                TaxAmount = taxAmount,
                ShippingCost = shippingCost,
                OverheadCost = overheadCost,
                FinalAmount = finalAmount,
                PaymentType = (PaymentType)(index % 3 + 1),
                Status = index % 11 == 0 && index != 0
                    ? InvoiceStatus.Pending
                    : InvoiceStatus.Settled,
                PriceTier = priceTier,
                CreatedAt = transactionDate,
                UpdatedAt = transactionDate
            };

            foreach (var item in items)
            {
                item.InvoiceId = invoice.Id;
                item.Invoice = invoice;
                invoice.Items.Add(item);
                invoice.InventoryMovements.Add(
                    CreateSaleMovement(
                        invoice,
                        item,
                        warehouse,
                        transactionDate));
            }

            invoice.GeneralLedgerEntries.AddRange(
                CreateSalesLedgerEntries(
                    invoice,
                    fiscalYear,
                    transactionDate));
            invoices.Add(invoice);
        }

        return invoices;
    }

    private static List<InvoiceItem> CreateMinimumSalesItems(
        IReadOnlyList<Product> products,
        DateTime transactionDate)
    {
        var thermalPaper = products[11];

        return
        [
            CreateSalesItem(
                thermalPaper,
                transactionDate,
                quantity: 1d,
                unitPrice: 50_000m,
                lineDiscount: 0m,
                lineTax: 0m)
        ];
    }

    private static List<InvoiceItem> CreateMaximumSalesItems(
        IReadOnlyList<Product> products,
        DateTime transactionDate)
    {
        return
        [
            CreateSalesItem(
                products[3],
                transactionDate,
                quantity: 1d,
                unitPrice: products[3].RetailPrice,
                lineDiscount: 0m,
                lineTax: 0m),
            CreateSalesItem(
                products[14],
                transactionDate,
                quantity: 1d,
                unitPrice: products[14].RetailPrice,
                lineDiscount: 0m,
                lineTax: 0m)
        ];
    }

    private static List<InvoiceItem> CreateRegularSalesItems(
        IReadOnlyList<Product> products,
        int invoiceIndex,
        DateTime transactionDate,
        PriceTier priceTier)
    {
        var desiredItemCount = 2 + invoiceIndex % 2;
        var selectedProductIds = new HashSet<Guid>();
        var items = new List<InvoiceItem>(desiredItemCount);
        var grossTotal = 0m;

        for (var offset = 0; offset < products.Count &&
             items.Count < desiredItemCount; offset++)
        {
            var productIndex =
                (invoiceIndex * 7 + offset * 4) % products.Count;
            var product = products[productIndex];

            if (!selectedProductIds.Add(product.Id))
            {
                continue;
            }

            var unitPrice = GetTierPrice(product, priceTier);
            var quantity = unitPrice switch
            {
                > 20_000_000m => 1d,
                > 5_000_000m => 1d + (invoiceIndex + offset) % 2,
                > 500_000m => 1d + (invoiceIndex + offset) % 3,
                _ => 4d + (invoiceIndex + offset) % 12
            };
            var grossLine = Round(
                unitPrice * Convert.ToDecimal(quantity));

            if (grossTotal + grossLine > 95_000_000m)
            {
                if (items.Count > 0)
                {
                    continue;
                }

                quantity = Math.Max(
                    1d,
                    Math.Floor(
                        Convert.ToDouble(
                            95_000_000m / unitPrice)));
                grossLine = Round(
                    unitPrice * Convert.ToDecimal(quantity));
            }

            var lineDiscount =
                (invoiceIndex + offset) % 5 == 0
                    ? Round(grossLine * 0.02m)
                    : 0m;
            var lineTax =
                (invoiceIndex + offset) % 7 == 0
                    ? Round(
                        (grossLine - lineDiscount) * 0.01m)
                    : 0m;

            items.Add(CreateSalesItem(
                product,
                transactionDate,
                quantity,
                unitPrice,
                lineDiscount,
                lineTax));
            grossTotal += grossLine;
        }

        return items;
    }

    private static InvoiceItem CreateSalesItem(
        Product product,
        DateTime transactionDate,
        double quantity,
        decimal unitPrice,
        decimal lineDiscount,
        decimal lineTax)
    {
        var grossLine = Round(
            unitPrice * Convert.ToDecimal(quantity));

        return new InvoiceItem
        {
            ProductId = product.Id,
            Product = product,
            Quantity = quantity,
            UnitPrice = Round(unitPrice),
            PurchasePriceAtSale = product.PurchasePrice,
            LineDiscount = Round(lineDiscount),
            LineTax = Round(lineTax),
            TotalLineAmount = Round(
                grossLine -
                lineDiscount +
                lineTax),
            CreatedAt = transactionDate,
            UpdatedAt = transactionDate,
            ServerId = null
        };
    }

    private static InventoryMovement CreateSaleMovement(
        Invoice invoice,
        InvoiceItem item,
        Warehouse warehouse,
        DateTime transactionDate)
    {
        return new InventoryMovement
        {
            ProductId = item.ProductId,
            Product = item.Product,
            WarehouseId = warehouse.Id,
            Warehouse = warehouse,
            InvoiceId = invoice.Id,
            Invoice = invoice,
            MovementType = InventoryMovementType.Sale,
            Quantity = item.Quantity,
            UnitCost = item.PurchasePriceAtSale,
            OccurredAt = transactionDate,
            ReferenceNumber = invoice.InvoiceNumber,
            CreatedAt = transactionDate,
            UpdatedAt = transactionDate
        };
    }

    private static IReadOnlyList<GeneralLedgerEntry>
        CreateSalesLedgerEntries(
            Invoice invoice,
            FiscalYear fiscalYear,
            DateTime transactionDate)
    {
        var (accountCode, accountName) = invoice.PaymentType switch
        {
            PaymentType.Cash => ("110100", "Cash"),
            PaymentType.Card => ("110200", "Bank and Card Clearing"),
            PaymentType.Credit =>
                ("120100", "Customer Accounts Receivable"),
            _ => throw new ArgumentOutOfRangeException(
                nameof(invoice.PaymentType))
        };
        var description =
            $"Seed journal for sales invoice {invoice.InvoiceNumber}";

        return
        [
            CreateLedgerEntry(
                invoice.Id,
                null,
                fiscalYear,
                $"{invoice.InvoiceNumber}-001",
                1,
                accountCode,
                accountName,
                LedgerAccountCategory.Asset,
                invoice.FinalAmount,
                0m,
                transactionDate,
                description,
                invoice,
                null),
            CreateLedgerEntry(
                invoice.Id,
                null,
                fiscalYear,
                $"{invoice.InvoiceNumber}-002",
                2,
                "410100",
                "Inventory Sales Revenue",
                LedgerAccountCategory.Revenue,
                0m,
                invoice.FinalAmount,
                transactionDate,
                description,
                invoice,
                null)
        ];
    }

    private static List<PurchaseInvoice> CreatePurchaseInvoices(
        IReadOnlyList<Product> products,
        Warehouse warehouse,
        FiscalYear fiscalYear)
    {
        var invoices = new List<PurchaseInvoice>(
            PurchaseInvoiceCount);

        for (var index = 0;
             index < PurchaseInvoiceCount;
             index++)
        {
            var transactionDate = new DateTime(
                2026,
                1,
                2,
                10,
                0,
                0,
                DateTimeKind.Utc).AddDays(index * 14);
            var invoiceNumber = $"SEED-P-2026-{index + 1:0000}";
            var items = CreatePurchaseItems(
                products,
                index,
                transactionDate);
            var grossTotal = Round(items.Sum(item =>
                Convert.ToDecimal(item.Quantity) *
                item.UnitCost));
            var lineDiscounts = items.Sum(item =>
                item.LineDiscount);
            var lineTaxes = items.Sum(item => item.LineTax);
            var afterLineDiscounts =
                grossTotal - lineDiscounts;
            var invoiceDiscount = index % 4 == 0
                ? Round(afterLineDiscounts * 0.005m)
                : 0m;
            var tax = index % 3 == 0
                ? Round(
                    (afterLineDiscounts - invoiceDiscount) *
                    0.02m)
                : 0m;
            var invoice = new PurchaseInvoice
            {
                InvoiceNumber = invoiceNumber,
                SupplierId = Guid.NewGuid(),
                SupplierName =
                    SupplierNames[index % SupplierNames.Length],
                WarehouseId = warehouse.Id,
                Warehouse = warehouse,
                FiscalYearId = fiscalYear.Id,
                FiscalYear = fiscalYear,
                TotalAmount = grossTotal,
                Discount = invoiceDiscount,
                Tax = tax,
                FinalAmount = Round(
                    afterLineDiscounts -
                    invoiceDiscount +
                    lineTaxes +
                    tax),
                CreatedAt = transactionDate,
                UpdatedAt = transactionDate
            };

            foreach (var item in items)
            {
                item.PurchaseInvoiceId = invoice.Id;
                item.PurchaseInvoice = invoice;
                invoice.Items.Add(item);
                invoice.InventoryMovements.Add(
                    CreatePurchaseMovement(
                        invoice,
                        item,
                        warehouse,
                        transactionDate));
            }

            invoice.GeneralLedgerEntries.AddRange(
                CreatePurchaseLedgerEntries(
                    invoice,
                    fiscalYear,
                    transactionDate));
            invoices.Add(invoice);
        }

        return invoices;
    }

    private static List<PurchaseInvoiceItem> CreatePurchaseItems(
        IReadOnlyList<Product> products,
        int invoiceIndex,
        DateTime transactionDate)
    {
        var desiredItemCount = 2 + invoiceIndex % 2;
        var selectedProductIds = new HashSet<Guid>();
        var items = new List<PurchaseInvoiceItem>(
            desiredItemCount);
        var grossTotal = 0m;

        for (var offset = 0; offset < products.Count &&
             items.Count < desiredItemCount; offset++)
        {
            var productIndex =
                (invoiceIndex * 3 + offset * 5) % products.Count;
            var product = products[productIndex];

            if (!selectedProductIds.Add(product.Id))
            {
                continue;
            }

            var quantity = product.PurchasePrice switch
            {
                > 20_000_000m => 1d,
                > 5_000_000m => 2d + invoiceIndex % 2,
                > 500_000m => 4d + (invoiceIndex + offset) % 4,
                _ => 30d + (invoiceIndex + offset) % 30
            };
            var grossLine = Round(
                product.PurchasePrice *
                Convert.ToDecimal(quantity));

            if (grossTotal + grossLine > 100_000_000m)
            {
                if (items.Count > 0)
                {
                    continue;
                }

                quantity = Math.Max(
                    1d,
                    Math.Floor(
                        Convert.ToDouble(
                            100_000_000m /
                            product.PurchasePrice)));
                grossLine = Round(
                    product.PurchasePrice *
                    Convert.ToDecimal(quantity));
            }

            var lineDiscount =
                (invoiceIndex + offset) % 4 == 0
                    ? Round(grossLine * 0.01m)
                    : 0m;
            var lineTax =
                (invoiceIndex + offset) % 6 == 0
                    ? Round(
                        (grossLine - lineDiscount) * 0.01m)
                    : 0m;
            items.Add(new PurchaseInvoiceItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = quantity,
                UnitCost = product.PurchasePrice,
                LineDiscount = lineDiscount,
                LineTax = lineTax,
                TotalLineAmount = Round(
                    grossLine -
                    lineDiscount +
                    lineTax),
                RetailPriceAfterPurchase = product.RetailPrice,
                CreatedAt = transactionDate,
                UpdatedAt = transactionDate
            });
            grossTotal += grossLine;
        }

        return items;
    }

    private static InventoryMovement CreatePurchaseMovement(
        PurchaseInvoice invoice,
        PurchaseInvoiceItem item,
        Warehouse warehouse,
        DateTime transactionDate)
    {
        return new InventoryMovement
        {
            ProductId = item.ProductId,
            Product = item.Product,
            WarehouseId = warehouse.Id,
            Warehouse = warehouse,
            PurchaseInvoiceId = invoice.Id,
            PurchaseInvoice = invoice,
            MovementType = InventoryMovementType.Purchase,
            Quantity = item.Quantity,
            UnitCost = item.UnitCost,
            OccurredAt = transactionDate,
            ReferenceNumber = invoice.InvoiceNumber,
            CreatedAt = transactionDate,
            UpdatedAt = transactionDate
        };
    }

    private static IReadOnlyList<GeneralLedgerEntry>
        CreatePurchaseLedgerEntries(
            PurchaseInvoice invoice,
            FiscalYear fiscalYear,
            DateTime transactionDate)
    {
        var description =
            $"Seed journal for purchase invoice {invoice.InvoiceNumber}";

        return
        [
            CreateLedgerEntry(
                null,
                invoice.Id,
                fiscalYear,
                $"{invoice.InvoiceNumber}-001",
                1,
                "130100",
                "Inventory Asset",
                LedgerAccountCategory.Asset,
                invoice.FinalAmount,
                0m,
                transactionDate,
                description,
                null,
                invoice),
            CreateLedgerEntry(
                null,
                invoice.Id,
                fiscalYear,
                $"{invoice.InvoiceNumber}-002",
                2,
                "210100",
                "Supplier Accounts Payable",
                LedgerAccountCategory.Liability,
                0m,
                invoice.FinalAmount,
                transactionDate,
                description,
                null,
                invoice)
        ];
    }

    private static GeneralLedgerEntry CreateLedgerEntry(
        Guid? invoiceId,
        Guid? purchaseInvoiceId,
        FiscalYear fiscalYear,
        string journalNumber,
        int sequenceNumber,
        string accountCode,
        string accountName,
        LedgerAccountCategory category,
        decimal debitAmount,
        decimal creditAmount,
        DateTime transactionDate,
        string description,
        Invoice? invoice,
        PurchaseInvoice? purchaseInvoice)
    {
        return new GeneralLedgerEntry
        {
            InvoiceId = invoiceId,
            Invoice = invoice,
            PurchaseInvoiceId = purchaseInvoiceId,
            PurchaseInvoice = purchaseInvoice,
            FiscalYearId = fiscalYear.Id,
            FiscalYear = fiscalYear,
            JournalNumber = journalNumber,
            SequenceNumber = sequenceNumber,
            AccountCode = accountCode,
            AccountName = accountName,
            Category = category,
            DebitAmount = Round(debitAmount),
            CreditAmount = Round(creditAmount),
            TransactionDate = transactionDate,
            Description = description,
            IsReversal = false,
            CreatedAt = transactionDate,
            UpdatedAt = transactionDate
        };
    }

    private static List<InventoryMovement>
        CreateOpeningAndReconciliationMovements(
            IReadOnlyList<Product> products,
            IReadOnlyList<Invoice> salesInvoices,
            IReadOnlyList<PurchaseInvoice> purchaseInvoices)
    {
        var salesMovements = salesInvoices
            .SelectMany(invoice => invoice.InventoryMovements)
            .ToList();
        var purchaseMovements = purchaseInvoices
            .SelectMany(invoice => invoice.InventoryMovements)
            .ToList();
        var result = new List<InventoryMovement>();

        foreach (var product in products)
        {
            foreach (var stock in product.WarehouseStocks)
            {
                var soldQuantity = salesMovements
                    .Where(movement =>
                        movement.ProductId == product.Id &&
                        movement.WarehouseId == stock.WarehouseId)
                    .Sum(movement => movement.Quantity);
                var purchasedQuantity = purchaseMovements
                    .Where(movement =>
                        movement.ProductId == product.Id &&
                        movement.WarehouseId == stock.WarehouseId)
                    .Sum(movement => movement.Quantity);
                var openingQuantity =
                    stock.CurrentStock +
                    soldQuantity -
                    purchasedQuantity;

                if (openingQuantity > 0.000001d)
                {
                    result.Add(CreateAdjustmentMovement(
                        product,
                        stock.Warehouse,
                        InventoryMovementType.AdjustmentIn,
                        openingQuantity,
                        SeedCreatedAtUtc,
                        $"OPENING-{product.Sku}-{stock.Warehouse.Code}"));
                }
                else if (openingQuantity < -0.000001d)
                {
                    result.Add(CreateAdjustmentMovement(
                        product,
                        stock.Warehouse,
                        InventoryMovementType.AdjustmentOut,
                        Math.Abs(openingQuantity),
                        HistoryEndUtc.AddHours(1),
                        $"RECON-{product.Sku}-{stock.Warehouse.Code}"));
                }
            }
        }

        return result;
    }

    private static InventoryMovement CreateAdjustmentMovement(
        Product product,
        Warehouse warehouse,
        InventoryMovementType movementType,
        double quantity,
        DateTime occurredAt,
        string referenceNumber)
    {
        return new InventoryMovement
        {
            ProductId = product.Id,
            Product = product,
            WarehouseId = warehouse.Id,
            Warehouse = warehouse,
            MovementType = movementType,
            Quantity = quantity,
            UnitCost = product.PurchasePrice,
            OccurredAt = occurredAt,
            ReferenceNumber = referenceNumber,
            CreatedAt = occurredAt,
            UpdatedAt = occurredAt
        };
    }

    private static List<AttendanceLog> CreateAttendanceLogs(
        AppUser admin,
        AppUser seller)
    {
        var logs = new List<AttendanceLog>();

        for (var month = 1; month <= 6; month++)
        {
            foreach (var day in new[] { 3, 8, 13, 18 })
            {
                if (month == 6 && day > 10)
                {
                    continue;
                }

                var date = new DateOnly(2026, month, day);
                logs.Add(CreateAttendanceLog(
                    admin,
                    date,
                    TimeSpan.FromHours(8),
                    8d + (day % 3) * 0.25d));
                logs.Add(CreateAttendanceLog(
                    seller,
                    date,
                    TimeSpan.FromHours(8.5),
                    7.5d + (day % 4) * 0.25d));
            }
        }

        return logs;
    }

    private static AttendanceLog CreateAttendanceLog(
        AppUser user,
        DateOnly date,
        TimeSpan loginTime,
        double workingHours)
    {
        var loginUtc = DateTime.SpecifyKind(
            date.ToDateTime(TimeOnly.MinValue).Add(loginTime),
            DateTimeKind.Utc);
        var logoutUtc = loginUtc.AddHours(workingHours);

        return new AttendanceLog
        {
            UserId = user.Id,
            User = user,
            LoginTime = loginUtc,
            LogoutTime = logoutUtc,
            TotalWorkingHours = workingHours,
            DateStamp = date,
            CreatedAt = loginUtc,
            UpdatedAt = logoutUtc
        };
    }

    private static void ValidateSeedGraph(
        IReadOnlyList<Product> products,
        IReadOnlyList<Invoice> salesInvoices,
        IReadOnlyList<PurchaseInvoice> purchaseInvoices,
        Guid sellerUserId)
    {
        if (products.Count != 15)
        {
            throw new InvalidOperationException(
                "The seed graph must contain exactly 15 products.");
        }

        var lowStockRows = products
            .SelectMany(product => product.WarehouseStocks)
            .Count(stock =>
                stock.CurrentStock <= stock.ReorderPoint);

        if (lowStockRows != 3)
        {
            throw new InvalidOperationException(
                "The seed graph must contain exactly three low-stock rows.");
        }

        if (salesInvoices.Count != SalesInvoiceCount ||
            purchaseInvoices.Count != PurchaseInvoiceCount)
        {
            throw new InvalidOperationException(
                "The historical transaction density is incomplete.");
        }

        var sellerInvoiceCount = salesInvoices.Count(invoice =>
            invoice.CreatedByUserId == sellerUserId);

        if (sellerInvoiceCount * 2 != salesInvoices.Count)
        {
            throw new InvalidOperationException(
                "Exactly half of seeded sales must belong to seller1.");
        }

        var transactionAmounts = salesInvoices
            .Select(invoice => invoice.FinalAmount)
            .Concat(purchaseInvoices.Select(invoice =>
                invoice.FinalAmount))
            .ToArray();

        if (transactionAmounts.Min() < MinimumTransactionAmount ||
            transactionAmounts.Max() > MaximumTransactionAmount ||
            !salesInvoices.Any(invoice =>
                invoice.FinalAmount == MinimumTransactionAmount) ||
            !salesInvoices.Any(invoice =>
                invoice.FinalAmount >= 100_000_000m))
        {
            throw new InvalidOperationException(
                "Seeded transaction values are outside the QA range.");
        }

        var allLedgerEntries = salesInvoices
            .SelectMany(invoice => invoice.GeneralLedgerEntries)
            .Concat(purchaseInvoices.SelectMany(invoice =>
                invoice.GeneralLedgerEntries))
            .ToList();

        if (allLedgerEntries.Count !=
            (SalesInvoiceCount + PurchaseInvoiceCount) * 2)
        {
            throw new InvalidOperationException(
                "Every seeded document must contain two ledger entries.");
        }

        foreach (var journal in allLedgerEntries.GroupBy(entry =>
                     entry.InvoiceId?.ToString() ??
                     entry.PurchaseInvoiceId?.ToString()))
        {
            var debit = Round(journal.Sum(entry =>
                entry.DebitAmount));
            var credit = Round(journal.Sum(entry =>
                entry.CreditAmount));

            if (debit != credit)
            {
                throw new InvalidOperationException(
                    $"Seed journal {journal.Key} is not balanced.");
            }
        }
    }

    private static decimal GetTierPrice(
        Product product,
        PriceTier priceTier)
    {
        return priceTier switch
        {
            PriceTier.Retail => product.RetailPrice,
            PriceTier.Wholesale => product.WholesalePrice,
            PriceTier.Partner => product.PartnerPrice,
            _ => product.RetailPrice
        };
    }

    private static decimal ApplyMarkup(
        decimal purchasePrice,
        decimal markupPercentage)
    {
        return Round(
            purchasePrice *
            (1m + markupPercentage / 100m));
    }

    private static DateTime InterpolateUtc(
        DateTime start,
        DateTime end,
        int index,
        int count)
    {
        if (count <= 1)
        {
            return start;
        }

        var offsetTicks =
            (end.Ticks - start.Ticks) * index / (count - 1);

        return new DateTime(
            start.Ticks + offsetTicks,
            DateTimeKind.Utc);
    }

    private static decimal Round(decimal value)
    {
        return decimal.Round(
            value,
            2,
            MidpointRounding.AwayFromZero);
    }

    private static IReadOnlyList<ProductDefinition>
        GetProductDefinitions()
    {
        return
        [
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000001"),
                "Wireless Barcode Scanner",
                "POS-SCN-2D-001",
                "POS Equipment",
                "2D wireless scanner with USB charging cradle.",
                4_800_000m,
                "Unit",
                "6262026000010",
                "/images/products/item01.svg",
                2d,
                5d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000002"),
                "Thermal Receipt Printer 80mm",
                "POS-PRN-80-002",
                "POS Equipment",
                "High-speed USB and LAN thermal receipt printer.",
                7_200_000m,
                "Unit",
                "6262026000027",
                "/images/products/item02.svg",
                14d,
                4d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000003"),
                "Touch POS Terminal",
                "POS-TERM-15-003",
                "POS Equipment",
                "15-inch touch terminal for retail checkout stations.",
                18_000_000m,
                "Unit",
                "6262026000034",
                "/images/products/item03.svg",
                9d,
                3d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000004"),
                "Business Laptop 15",
                "CMP-LTP-I7-004",
                "Computing",
                "Business laptop with 16 GB RAM and NVMe storage.",
                52_000_000m,
                "Unit",
                "6262026000041",
                "/images/products/item04.svg",
                8d,
                2d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000005"),
                "IPS Office Monitor 24",
                "CMP-MON-24-005",
                "Computing",
                "Full HD IPS monitor with adjustable office stand.",
                11_200_000m,
                "Unit",
                "6262026000058",
                "/images/products/item05.svg",
                16d,
                5d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000006"),
                "Mechanical Office Keyboard",
                "ACC-KBD-MECH-006",
                "Accessories",
                "Durable mechanical keyboard with bilingual keycaps.",
                2_400_000m,
                "Unit",
                "6262026000065",
                "/images/products/item06.svg",
                25d,
                8d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000007"),
                "Wireless Precision Mouse",
                "ACC-MSE-WL-007",
                "Accessories",
                "Rechargeable wireless mouse for office workstations.",
                1_200_000m,
                "Unit",
                "6262026000072",
                "/images/products/item07.svg",
                3d,
                6d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000008"),
                "Dual-Band Business Router",
                "NET-RTR-AX-008",
                "Networking",
                "Secure dual-band router with guest network support.",
                8_000_000m,
                "Unit",
                "6262026000089",
                "/images/products/item08.svg",
                12d,
                4d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000009"),
                "NVMe SSD 1TB",
                "STG-SSD-1T-009",
                "Storage",
                "High endurance 1 TB NVMe solid-state drive.",
                6_000_000m,
                "Unit",
                "6262026000096",
                "/images/products/item09.svg",
                10d,
                3d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000010"),
                "Industrial UPS 3000VA",
                "PWR-UPS-3K-010",
                "Power",
                "Online UPS for servers, POS clusters, and network racks.",
                32_000_000m,
                "Unit",
                "6262026000102",
                "/images/products/item10.svg",
                6d,
                2d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000011"),
                "Duplex Laser Printer",
                "OFF-LSR-DPX-011",
                "Office Equipment",
                "Network laser printer with automatic duplex output.",
                24_000_000m,
                "Unit",
                "6262026000119",
                "/images/products/item11.svg",
                7d,
                2d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000012"),
                "Thermal Paper Roll",
                "CON-PPR-80-012",
                "Consumables",
                "80 mm BPA-free thermal paper roll for POS printers.",
                40_000m,
                "Roll",
                "6262026000126",
                "/images/products/item12.svg",
                1d,
                20d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000013"),
                "Electronic Cash Drawer",
                "POS-DRW-5B-013",
                "POS Equipment",
                "Five-bill electronic cash drawer with RJ11 trigger.",
                4_000_000m,
                "Unit",
                "6262026000133",
                "/images/products/item13.svg",
                11d,
                3d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000014"),
                "Smart Industrial Scale",
                "IND-SCL-30-014",
                "Industrial",
                "30 kg digital scale with serial POS connectivity.",
                12_000_000m,
                "Unit",
                "6262026000140",
                "/images/products/item14.svg",
                8d,
                2d),
            new(
                Guid.Parse("d4000000-0000-4000-8000-000000000015"),
                "Eight-Camera Security Kit",
                "SEC-CCTV-8-015",
                "Security",
                "Eight-camera NVR surveillance package with storage.",
                40_000_000m,
                "Kit",
                "6262026000157",
                "/images/products/item15.svg",
                5d,
                2d)
        ];
    }

    private sealed record SeedUsers(
        AppUser Admin,
        AppUser Seller);

    private sealed record ProductDefinition(
        Guid Id,
        string Name,
        string Sku,
        string Category,
        string Description,
        decimal PurchasePrice,
        string Unit,
        string PrimaryBarcode,
        string ImagePath,
        double MainStock,
        double ReorderPoint);
}
