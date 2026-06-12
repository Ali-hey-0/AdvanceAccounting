using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.CRM.Models;
using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Sales.Models;
using AdvancedAccounting.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Globalization;

namespace AdvancedAccounting.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();

    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public DbSet<WarehouseStock> WarehouseStocks => Set<WarehouseStock>();

    public DbSet<PurchaseInvoice> PurchaseInvoices => Set<PurchaseInvoice>();

    public DbSet<PurchaseInvoiceItem> PurchaseInvoiceItems =>
        Set<PurchaseInvoiceItem>();

    public DbSet<InventoryMovement> InventoryMovements =>
        Set<InventoryMovement>();

    public DbSet<Invoice> Invoices => Set<Invoice>();

    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<Cheque> Cheques => Set<Cheque>();

    public DbSet<GeneralLedgerEntry> GeneralLedgerEntries =>
        Set<GeneralLedgerEntry>();

    public DbSet<FiscalYear> FiscalYears => Set<FiscalYear>();

    public DbSet<OperationalExpense> OperationalExpenses =>
        Set<OperationalExpense>();

    public DbSet<CustomerClubCard> CustomerClubCards =>
        Set<CustomerClubCard>();

    public DbSet<Reminder> Reminders => Set<Reminder>();

    public DbSet<AppUser> AppUsers => Set<AppUser>();

    public DbSet<AttendanceLog> AttendanceLogs => Set<AttendanceLog>();

    public DbSet<LicenseConfiguration> LicenseConfigurations =>
        Set<LicenseConfiguration>();

    protected override void OnConfiguring(
        DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");

            entity.HasKey(product => product.Id);
            entity.Property(product => product.Id)
                .ValueGeneratedNever();

            entity.Property(product => product.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(product => product.Sku)
                .HasMaxLength(64)
                .IsRequired();

            entity.HasIndex(product => product.Sku)
                .IsUnique();

            entity.Property(product => product.Description)
                .HasMaxLength(1000);

            entity.Property(product => product.Category)
                .HasMaxLength(100)
                .HasDefaultValue(string.Empty)
                .IsRequired();

            entity.Property(product => product.ImagePath)
                .HasMaxLength(300);

            entity.HasIndex(product => product.Category);

            entity.Property(product => product.PurchasePrice)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(product => product.RetailPrice)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(product => product.WholesalePrice)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m)
                .IsRequired();

            entity.Property(product => product.PartnerPrice)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m)
                .IsRequired();

            entity.Property(product => product.Unit)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(product => product.IsSynced)
                .HasDefaultValue(false);

            entity.Property(product => product.IsDeleted)
                .HasDefaultValue(false);

            entity.Property(product => product.CreatedAt)
                .IsRequired();

            entity.Property(product => product.UpdatedAt)
                .IsRequired()
                .IsConcurrencyToken();

            entity.HasIndex(product => product.IsSynced);

            entity.HasIndex(product => product.ServerId)
                .IsUnique();

            entity.HasMany(product => product.Barcodes)
                .WithOne(barcode => barcode.Product)
                .HasForeignKey(barcode => barcode.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(product => product.WarehouseStocks)
                .WithOne(stock => stock.Product)
                .HasForeignKey(stock => stock.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasQueryFilter(product => !product.IsDeleted);
        });

        modelBuilder.Entity<ProductBarcode>(entity =>
        {
            entity.ToTable("ProductBarcodes");

            entity.HasKey(barcode => barcode.Id);
            entity.Property(barcode => barcode.Id)
                .ValueGeneratedNever();

            entity.Property(barcode => barcode.Value)
                .HasMaxLength(128)
                .UseCollation("NOCASE")
                .IsRequired();

            entity.HasIndex(barcode => barcode.Value)
                .IsUnique();

            entity.HasIndex(barcode => barcode.ProductId);

            ConfigureSyncEntity(entity);

            entity.HasQueryFilter(barcode => !barcode.IsDeleted);
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("Warehouses");

            entity.HasKey(warehouse => warehouse.Id);
            entity.Property(warehouse => warehouse.Id)
                .ValueGeneratedNever();

            entity.Property(warehouse => warehouse.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(warehouse => warehouse.Code)
                .HasMaxLength(64)
                .IsRequired();

            entity.HasIndex(warehouse => warehouse.Code)
                .IsUnique();

            entity.HasMany(warehouse => warehouse.Stocks)
                .WithOne(stock => stock.Warehouse)
                .HasForeignKey(stock => stock.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            ConfigureSyncEntity(entity);

            entity.HasData(new Warehouse
            {
                Id = Warehouse.DefaultWarehouseId,
                Name = "Main Warehouse",
                Code = "MAIN",
                IsSynced = false,
                IsDeleted = false,
                CreatedAt = new DateTime(
                    2026,
                    1,
                    1,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc),
                UpdatedAt = new DateTime(
                    2026,
                    1,
                    1,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc)
            });

            entity.HasQueryFilter(warehouse => !warehouse.IsDeleted);
        });

        modelBuilder.Entity<WarehouseStock>(entity =>
        {
            entity.ToTable("WarehouseStocks");

            entity.HasKey(stock => stock.Id);
            entity.Property(stock => stock.Id)
                .ValueGeneratedNever();

            entity.Property(stock => stock.CurrentStock)
                .IsRequired();

            entity.Property(stock => stock.ReorderPoint)
                .HasDefaultValue(0d)
                .IsRequired();

            entity.HasIndex(stock => stock.ProductId);
            entity.HasIndex(stock => stock.WarehouseId);

            entity.HasIndex(stock => new
                {
                    stock.ProductId,
                    stock.WarehouseId
                })
                .IsUnique();

            ConfigureSyncEntity(entity);

            entity.HasQueryFilter(stock => !stock.IsDeleted);
        });

        modelBuilder.Entity<PurchaseInvoice>(entity =>
        {
            entity.ToTable("PurchaseInvoices");

            entity.HasKey(invoice => invoice.Id);
            entity.Property(invoice => invoice.Id)
                .ValueGeneratedNever();

            entity.Property(invoice => invoice.InvoiceNumber)
                .HasMaxLength(64)
                .IsRequired();
            entity.HasIndex(invoice => invoice.InvoiceNumber)
                .IsUnique();

            entity.Property(invoice => invoice.SupplierName)
                .HasMaxLength(200)
                .IsRequired();
            entity.HasIndex(invoice => invoice.SupplierId);
            entity.HasIndex(invoice => invoice.WarehouseId);
            entity.HasIndex(invoice => invoice.FiscalYearId);
            entity.HasIndex(invoice => invoice.CreatedAt);

            entity.Property(invoice => invoice.TotalAmount)
                .HasPrecision(18, 2)
                .IsRequired();
            entity.Property(invoice => invoice.Discount)
                .HasPrecision(18, 2)
                .IsRequired();
            entity.Property(invoice => invoice.Tax)
                .HasPrecision(18, 2)
                .IsRequired();
            entity.Property(invoice => invoice.FinalAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.HasOne(invoice => invoice.Warehouse)
                .WithMany()
                .HasForeignKey(invoice => invoice.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(invoice => invoice.FiscalYear)
                .WithMany(year => year.PurchaseInvoices)
                .HasForeignKey(invoice => invoice.FiscalYearId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(invoice => invoice.Items)
                .WithOne(item => item.PurchaseInvoice)
                .HasForeignKey(item => item.PurchaseInvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(invoice => invoice.InventoryMovements)
                .WithOne(movement => movement.PurchaseInvoice)
                .HasForeignKey(movement => movement.PurchaseInvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(invoice => invoice.GeneralLedgerEntries)
                .WithOne(entry => entry.PurchaseInvoice)
                .HasForeignKey(entry => entry.PurchaseInvoiceId)
                .OnDelete(DeleteBehavior.Restrict);

            ConfigureSyncEntity(entity);
            entity.HasQueryFilter(invoice => !invoice.IsDeleted);
        });

        modelBuilder.Entity<PurchaseInvoiceItem>(entity =>
        {
            entity.ToTable("PurchaseInvoiceItems");

            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id)
                .ValueGeneratedNever();
            entity.Property(item => item.Quantity)
                .IsRequired();
            entity.Property(item => item.UnitCost)
                .HasPrecision(18, 2)
                .IsRequired();
            entity.Property(item => item.LineDiscount)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m)
                .IsRequired();
            entity.Property(item => item.LineTax)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m)
                .IsRequired();
            entity.Property(item => item.TotalLineAmount)
                .HasPrecision(18, 2)
                .IsRequired();
            entity.Property(item => item.RetailPriceAfterPurchase)
                .HasPrecision(18, 2);

            entity.HasIndex(item => item.PurchaseInvoiceId);
            entity.HasIndex(item => item.ProductId);
            entity.HasIndex(item => new
                {
                    item.PurchaseInvoiceId,
                    item.ProductId
                })
                .IsUnique();

            entity.HasOne(item => item.Product)
                .WithMany()
                .HasForeignKey(item => item.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            ConfigureSyncEntity(entity);
            entity.HasQueryFilter(item => !item.IsDeleted);
        });

        modelBuilder.Entity<InventoryMovement>(entity =>
        {
            entity.ToTable("InventoryMovements");

            entity.HasKey(movement => movement.Id);
            entity.Property(movement => movement.Id)
                .ValueGeneratedNever();
            entity.Property(movement => movement.MovementType)
                .HasConversion<int>()
                .IsRequired();
            entity.Property(movement => movement.Quantity)
                .IsRequired();
            entity.Property(movement => movement.UnitCost)
                .HasPrecision(18, 2)
                .IsRequired();
            entity.Property(movement => movement.OccurredAt)
                .IsRequired();
            entity.Property(movement => movement.ReferenceNumber)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(movement => movement.ProductId);
            entity.HasIndex(movement => movement.WarehouseId);
            entity.HasIndex(movement => movement.OccurredAt);
            entity.HasIndex(movement => movement.InvoiceId);
            entity.HasIndex(movement => movement.PurchaseInvoiceId);

            entity.HasOne(movement => movement.Product)
                .WithMany()
                .HasForeignKey(movement => movement.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(movement => movement.Warehouse)
                .WithMany()
                .HasForeignKey(movement => movement.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(movement => movement.Invoice)
                .WithMany(invoice => invoice.InventoryMovements)
                .HasForeignKey(movement => movement.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);

            ConfigureSyncEntity(entity);
            entity.HasQueryFilter(movement => !movement.IsDeleted);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("Invoices");

            entity.HasKey(invoice => invoice.Id);
            entity.Property(invoice => invoice.Id)
                .ValueGeneratedNever();

            entity.Property(invoice => invoice.InvoiceNumber)
                .HasMaxLength(64)
                .IsRequired();

            entity.HasIndex(invoice => invoice.InvoiceNumber)
                .IsUnique();

            entity.Property(invoice => invoice.CustomerName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(invoice => invoice.CustomerPhone)
                .HasMaxLength(32)
                .UseCollation("NOCASE");

            entity.HasIndex(invoice => invoice.CustomerClubCardId);
            entity.HasIndex(invoice => invoice.FiscalYearId);
            entity.HasIndex(invoice => invoice.CreatedByUserId);

            entity.Property(invoice => invoice.WarehouseId)
                .HasDefaultValue(Warehouse.DefaultWarehouseId)
                .IsRequired();

            entity.Property(invoice => invoice.TotalAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(invoice => invoice.Discount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(invoice => invoice.TaxRate)
                .HasPrecision(9, 4)
                .IsRequired();

            entity.Property(invoice => invoice.TaxAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(invoice => invoice.ShippingCost)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(invoice => invoice.OverheadCost)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(invoice => invoice.FinalAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(invoice => invoice.PaymentType)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(invoice => invoice.Status)
                .HasConversion<int>()
                .HasDefaultValue(InvoiceStatus.Settled)
                .IsRequired();

            entity.Property(invoice => invoice.PriceTier)
                .HasConversion<int>()
                .HasDefaultValue(PriceTier.Retail)
                .IsRequired();

            entity.Property(invoice => invoice.IsSynced)
                .HasDefaultValue(false);

            entity.Property(invoice => invoice.IsDeleted)
                .HasDefaultValue(false);

            entity.Property(invoice => invoice.CreatedAt)
                .IsRequired();

            entity.Property(invoice => invoice.UpdatedAt)
                .IsRequired()
                .IsConcurrencyToken();

            entity.HasIndex(invoice => invoice.CreatedAt);
            entity.HasIndex(invoice => invoice.WarehouseId);
            entity.HasIndex(invoice => invoice.PaymentType);
            entity.HasIndex(invoice => invoice.Status);
            entity.HasIndex(invoice => invoice.IsSynced);

            entity.HasIndex(invoice => invoice.ServerId)
                .IsUnique();

            entity.HasMany(invoice => invoice.Items)
                .WithOne(item => item.Invoice)
                .HasForeignKey(item => item.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(invoice => invoice.GeneralLedgerEntries)
                .WithOne(entry => entry.Invoice)
                .HasForeignKey(entry => entry.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(invoice => invoice.Warehouse)
                .WithMany()
                .HasForeignKey(invoice => invoice.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(invoice => invoice.CustomerClubCard)
                .WithMany()
                .HasForeignKey(invoice => invoice.CustomerClubCardId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(invoice => invoice.FiscalYear)
                .WithMany(year => year.SalesInvoices)
                .HasForeignKey(invoice => invoice.FiscalYearId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(invoice => invoice.CreatedByUser)
                .WithMany(user => user.CreatedInvoices)
                .HasForeignKey(invoice => invoice.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasQueryFilter(invoice => !invoice.IsDeleted);
        });

        modelBuilder.Entity<InvoiceItem>(entity =>
        {
            entity.ToTable("InvoiceItems");

            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id)
                .ValueGeneratedNever();

            entity.Property(item => item.Quantity)
                .IsRequired();

            entity.Property(item => item.UnitPrice)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(item => item.PurchasePriceAtSale)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(item => item.LineDiscount)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m)
                .IsRequired();

            entity.Property(item => item.LineTax)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m)
                .IsRequired();

            entity.Property(item => item.TotalLineAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(item => item.IsSynced)
                .HasDefaultValue(false);

            entity.Property(item => item.IsDeleted)
                .HasDefaultValue(false);

            entity.Property(item => item.CreatedAt)
                .IsRequired();

            entity.Property(item => item.UpdatedAt)
                .IsRequired()
                .IsConcurrencyToken();

            entity.HasIndex(item => item.InvoiceId);
            entity.HasIndex(item => item.ProductId);
            entity.HasIndex(item => item.IsSynced);

            entity.HasIndex(item => new
                {
                    item.InvoiceId,
                    item.ProductId
                })
                .IsUnique();

            entity.HasIndex(item => item.ServerId)
                .IsUnique();

            entity.HasOne(item => item.Product)
                .WithMany()
                .HasForeignKey(item => item.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasQueryFilter(item => !item.IsDeleted);
        });

        modelBuilder.Entity<Cheque>(entity =>
        {
            entity.ToTable("Cheques");

            entity.HasKey(cheque => cheque.Id);
            entity.Property(cheque => cheque.Id)
                .ValueGeneratedNever();

            entity.Property(cheque => cheque.ChequeNumber)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(cheque => cheque.BankName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(cheque => cheque.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(cheque => cheque.DueDate)
                .IsRequired();

            entity.Property(cheque => cheque.Type)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(cheque => cheque.Status)
                .HasConversion<int>()
                .HasDefaultValue(ChequeStatus.Registered)
                .IsRequired();

            entity.Property(cheque => cheque.CustomerName)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasIndex(cheque => cheque.ChequeNumber);
            entity.HasIndex(cheque => cheque.DueDate);
            entity.HasIndex(cheque => cheque.Status);
            entity.HasIndex(cheque => cheque.Type);

            ConfigureSyncEntity(entity);

            entity.HasQueryFilter(cheque => !cheque.IsDeleted);
        });

        modelBuilder.Entity<GeneralLedgerEntry>(entity =>
        {
            entity.ToTable(
                "GeneralLedgerEntries",
                table => table.HasCheckConstraint(
                    "CK_GeneralLedgerEntries_DebitCredit",
                    """
                    CAST(DebitAmount AS REAL) >= 0
                    AND CAST(CreditAmount AS REAL) >= 0
                    AND NOT (
                        CAST(DebitAmount AS REAL) > 0
                        AND CAST(CreditAmount AS REAL) > 0
                    )
                    """));

            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Id)
                .ValueGeneratedNever();

            entity.Property(entry => entry.JournalNumber)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(entry => entry.SequenceNumber)
                .IsRequired();

            entity.Property(entry => entry.AccountCode)
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(entry => entry.AccountName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(entry => entry.Category)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(entry => entry.DebitAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(entry => entry.CreditAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(entry => entry.TransactionDate)
                .IsRequired();

            entity.Property(entry => entry.Description)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(entry => entry.IsReversal)
                .HasDefaultValue(false);

            entity.HasIndex(entry => entry.JournalNumber)
                .IsUnique();
            entity.HasIndex(entry => entry.AccountCode);
            entity.HasIndex(entry => entry.TransactionDate);
            entity.HasIndex(entry => entry.InvoiceId);
            entity.HasIndex(entry => entry.PurchaseInvoiceId);
            entity.HasIndex(entry => entry.FiscalYearId);
            entity.HasIndex(entry => entry.ContactId);

            ConfigureSyncEntity(entity);

            entity.HasQueryFilter(entry => !entry.IsDeleted);
        });

        modelBuilder.Entity<FiscalYear>(entity =>
        {
            entity.ToTable(
                "FiscalYears",
                table => table.HasCheckConstraint(
                    "CK_FiscalYears_DateRange",
                    "\"EndDate\" >= \"StartDate\""));

            entity.HasKey(year => year.Id);
            entity.Property(year => year.Id)
                .ValueGeneratedNever();
            entity.Property(year => year.YearName)
                .HasMaxLength(64)
                .IsRequired();
            entity.Property(year => year.StartDate)
                .IsRequired();
            entity.Property(year => year.EndDate)
                .IsRequired();
            entity.Property(year => year.IsClosed)
                .HasDefaultValue(false)
                .IsRequired();

            entity.HasIndex(year => year.YearName)
                .IsUnique();
            entity.HasIndex(year => new
                {
                    year.StartDate,
                    year.EndDate
                });
            entity.HasIndex(year => year.IsClosed);

            ConfigureSyncEntity(entity);
            entity.HasQueryFilter(year => !year.IsDeleted);
        });

        modelBuilder.Entity<OperationalExpense>(entity =>
        {
            entity.ToTable("OperationalExpenses");

            entity.HasKey(expense => expense.Id);
            entity.Property(expense => expense.Id)
                .ValueGeneratedNever();
            entity.Property(expense => expense.Description)
                .HasMaxLength(500)
                .IsRequired();
            entity.Property(expense => expense.AccountCode)
                .HasMaxLength(32)
                .IsRequired();
            entity.Property(expense => expense.Amount)
                .HasPrecision(18, 2)
                .IsRequired();
            entity.Property(expense => expense.ExpenseDate)
                .IsRequired();

            entity.HasIndex(expense => expense.FiscalYearId);
            entity.HasIndex(expense => expense.ExpenseDate);
            entity.HasOne(expense => expense.FiscalYear)
                .WithMany()
                .HasForeignKey(expense => expense.FiscalYearId)
                .OnDelete(DeleteBehavior.Restrict);

            ConfigureSyncEntity(entity);
            entity.HasQueryFilter(expense => !expense.IsDeleted);
        });

        modelBuilder.Entity<CustomerClubCard>(entity =>
        {
            entity.ToTable("CustomerClubCards");

            entity.HasKey(card => card.Id);
            entity.Property(card => card.Id)
                .ValueGeneratedNever();
            entity.Property(card => card.CustomerName)
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(card => card.PhoneNumber)
                .HasMaxLength(32)
                .UseCollation("NOCASE")
                .IsRequired();
            entity.Property(card => card.LoyaltyPoints)
                .HasDefaultValue(0)
                .IsRequired();
            entity.Property(card => card.TotalSpent)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m)
                .IsRequired();
            entity.Property(card => card.Tier)
                .HasConversion<int>()
                .HasDefaultValue(CustomerTier.Bronze)
                .IsRequired();

            entity.HasIndex(card => card.PhoneNumber)
                .IsUnique();
            entity.HasIndex(card => card.Tier);

            ConfigureSyncEntity(entity);
            entity.HasQueryFilter(card => !card.IsDeleted);
        });

        modelBuilder.Entity<Reminder>(entity =>
        {
            entity.ToTable("Reminders");

            entity.HasKey(reminder => reminder.Id);
            entity.Property(reminder => reminder.Id)
                .ValueGeneratedNever();
            entity.Property(reminder => reminder.Title)
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(reminder => reminder.Description)
                .HasMaxLength(1000);
            entity.Property(reminder => reminder.TargetDate)
                .IsRequired();
            entity.Property(reminder => reminder.IsCompleted)
                .HasDefaultValue(false)
                .IsRequired();
            entity.Property(reminder => reminder.IntervalDays)
                .HasDefaultValue(0)
                .IsRequired();
            entity.Property(reminder => reminder.RepeatCount)
                .HasDefaultValue(0)
                .IsRequired();
            entity.Property(reminder => reminder.RemainingRepeats)
                .HasDefaultValue(0)
                .IsRequired();

            entity.HasIndex(reminder => reminder.TargetDate);
            entity.HasIndex(reminder => reminder.IsCompleted);
            entity.HasIndex(reminder => reminder.SeriesId);

            ConfigureSyncEntity(entity);
            entity.HasQueryFilter(reminder => !reminder.IsDeleted);
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("AppUsers");

            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id)
                .ValueGeneratedNever();
            entity.Property(user => user.Username)
                .HasMaxLength(64)
                .UseCollation("NOCASE")
                .IsRequired();
            entity.Property(user => user.FullName)
                .HasMaxLength(200)
                .IsRequired();
            entity.Property(user => user.Email)
                .HasMaxLength(254)
                .UseCollation("NOCASE");
            entity.Property(user => user.PasswordHash)
                .HasMaxLength(512)
                .IsRequired();
            entity.Property(user => user.Role)
                .HasConversion<int>()
                .IsRequired();
            entity.Property(user => user.IsActive)
                .HasDefaultValue(true)
                .IsRequired();

            entity.HasIndex(user => user.Username)
                .IsUnique();
            entity.HasIndex(user => user.Email)
                .IsUnique();
            entity.HasIndex(user => user.Role);
            entity.HasIndex(user => user.IsActive);

            ConfigureSyncEntity(entity);
            entity.HasQueryFilter(user => !user.IsDeleted);
        });

        modelBuilder.Entity<AttendanceLog>(entity =>
        {
            entity.ToTable(
                "AttendanceLogs",
                table => table.HasCheckConstraint(
                    "CK_AttendanceLogs_WorkingHours",
                    "\"TotalWorkingHours\" >= 0"));

            entity.HasKey(log => log.Id);
            entity.Property(log => log.Id)
                .ValueGeneratedNever();
            entity.Property(log => log.LoginTime)
                .IsRequired();
            entity.Property(log => log.TotalWorkingHours)
                .HasDefaultValue(0d)
                .IsRequired();
            entity.Property(log => log.DateStamp)
                .IsRequired();

            entity.HasIndex(log => log.UserId);
            entity.HasIndex(log => log.LoginTime);
            entity.HasIndex(log => log.DateStamp);
            entity.HasIndex(log => new
                {
                    log.UserId,
                    log.DateStamp
                });

            entity.HasOne(log => log.User)
                .WithMany(user => user.AttendanceLogs)
                .HasForeignKey(log => log.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            ConfigureSyncEntity(entity);
            entity.HasQueryFilter(log => !log.IsDeleted);
        });

        modelBuilder.Entity<LicenseConfiguration>(entity =>
        {
            entity.ToTable("LicenseConfigurations");

            entity.HasKey(configuration => configuration.Id);
            entity.Property(configuration => configuration.Id)
                .ValueGeneratedNever();
            entity.Property(configuration => configuration.LicenseKey)
                .HasMaxLength(4096)
                .IsRequired();
            entity.Property(configuration =>
                    configuration.DeviceFingerprint)
                .HasMaxLength(64)
                .IsFixedLength()
                .IsRequired();
            entity.Property(configuration => configuration.LicenseType)
                .HasConversion<int>()
                .IsRequired();
            entity.Property(configuration => configuration.ExpirationDate)
                .IsRequired();
            entity.Property(configuration => configuration.ActivatedAt)
                .IsRequired();
            entity.Property(configuration => configuration.UpdatedAt)
                .IsRequired()
                .IsConcurrencyToken();

            entity.HasIndex(configuration =>
                    configuration.DeviceFingerprint);
            entity.HasIndex(configuration =>
                    configuration.ExpirationDate);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");

            entity.HasKey(log => log.Id);
            entity.Property(log => log.Id)
                .ValueGeneratedNever();

            entity.Property(log => log.Timestamp)
                .IsRequired();

            entity.Property(log => log.ActionType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(log => log.EntityName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(log => log.EntityId)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(log => log.Details)
                .IsRequired();

            entity.Property(log => log.IsSynced)
                .HasDefaultValue(false);

            entity.Property(log => log.IsDeleted)
                .HasDefaultValue(false);

            entity.Property(log => log.CreatedAt)
                .IsRequired();

            entity.Property(log => log.UpdatedAt)
                .IsRequired()
                .IsConcurrencyToken();

            entity.HasIndex(log => log.Timestamp);
            entity.HasIndex(log => log.ActionType);
            entity.HasIndex(log => log.EntityName);
            entity.HasIndex(log => log.EntityId);
            entity.HasIndex(log => log.IsSynced);

            entity.HasIndex(log => log.ServerId)
                .IsUnique();

            entity.HasQueryFilter(log => !log.IsDeleted);
        });

        ApplyInvariantDateConverters(modelBuilder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepareSyncMetadata();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        PrepareSyncMetadata();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void PrepareSyncMetadata()
    {
        var utcNow = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<SyncEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    PrepareAddedEntity(entry, utcNow);
                    break;

                case EntityState.Modified when HasBusinessChanges(entry):
                    entry.Entity.UpdatedAt = utcNow;
                    entry.Entity.IsSynced = false;
                    break;
            }
        }
    }

    private static void PrepareAddedEntity(
        EntityEntry<SyncEntity> entry,
        DateTime utcNow)
    {
        if (entry.Entity.Id == Guid.Empty)
        {
            entry.Entity.Id = Guid.NewGuid();
        }

        entry.Entity.IsSynced = false;
        entry.Entity.IsDeleted = false;

        if (entry.Entity.CreatedAt == default)
        {
            entry.Entity.CreatedAt = utcNow;
        }

        if (entry.Entity.UpdatedAt == default)
        {
            entry.Entity.UpdatedAt = entry.Entity.CreatedAt;
        }
    }

    private static bool HasBusinessChanges(EntityEntry<SyncEntity> entry)
    {
        return entry.Properties.Any(property =>
            property.IsModified &&
            property.Metadata.Name is not nameof(SyncEntity.IsSynced)
                and not nameof(SyncEntity.ServerId)
                and not nameof(SyncEntity.UpdatedAt));
    }

    private static void ConfigureSyncEntity<TEntity>(
        EntityTypeBuilder<TEntity> entity)
        where TEntity : SyncEntity
    {
        entity.Property(item => item.IsSynced)
            .HasDefaultValue(false);

        entity.Property(item => item.IsDeleted)
            .HasDefaultValue(false);

        entity.Property(item => item.CreatedAt)
            .IsRequired();

        entity.Property(item => item.UpdatedAt)
            .IsRequired()
            .IsConcurrencyToken();

        entity.HasIndex(item => item.IsSynced);

        entity.HasIndex(item => item.ServerId)
            .IsUnique();
    }

    private static void ApplyInvariantDateConverters(
        ModelBuilder modelBuilder)
    {
        var dateTimeConverter = new ValueConverter<DateTime, string>(
            value => SerializeDateTime(value),
            value => DeserializeDateTime(value));
        var nullableDateTimeConverter =
            new ValueConverter<DateTime?, string?>(
                value => value.HasValue
                    ? SerializeDateTime(value.Value)
                    : null,
                value => string.IsNullOrWhiteSpace(value)
                    ? null
                    : DeserializeDateTime(value));
        var dateOnlyConverter = new ValueConverter<DateOnly, string>(
            value => SerializeDateOnly(value),
            value => DeserializeDateOnly(value));
        var nullableDateOnlyConverter =
            new ValueConverter<DateOnly?, string?>(
                value => value.HasValue
                    ? SerializeDateOnly(value.Value)
                    : null,
                value => string.IsNullOrWhiteSpace(value)
                    ? null
                    : DeserializeDateOnly(value));

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(dateTimeConverter);
                    property.SetColumnType("TEXT");
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(
                        nullableDateTimeConverter);
                    property.SetColumnType("TEXT");
                }
                else if (property.ClrType == typeof(DateOnly))
                {
                    property.SetValueConverter(dateOnlyConverter);
                    property.SetColumnType("TEXT");
                }
                else if (property.ClrType == typeof(DateOnly?))
                {
                    property.SetValueConverter(
                        nullableDateOnlyConverter);
                    property.SetColumnType("TEXT");
                }
            }
        }
    }

    private static string SerializeDateTime(DateTime value)
    {
        var utcValue = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return utcValue.ToString("O", CultureInfo.InvariantCulture);
    }

    private static DateTime DeserializeDateTime(string value)
    {
        if (!DateTime.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces |
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            throw new FormatException(
                $"Database date value '{value}' is not a valid " +
                "culture-invariant date.");
        }

        return DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
    }

    private static string SerializeDateOnly(DateOnly value)
    {
        return value.ToString(
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture);
    }

    private static DateOnly DeserializeDateOnly(string value)
    {
        if (!DateOnly.TryParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            throw new FormatException(
                $"Database date-only value '{value}' is not a valid " +
                "ISO 8601 date.");
        }

        return parsed;
    }
}
