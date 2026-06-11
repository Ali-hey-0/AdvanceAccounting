using Microsoft.Extensions.Logging;

using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Data;
using AdvancedAccounting.Modules.Core.Repositories;
using AdvancedAccounting.Modules.Core.Services;
using AdvancedAccounting.Modules.Financial.Repositories;
using AdvancedAccounting.Modules.Financial.Services;
using AdvancedAccounting.Modules.Inventory.Repositories;
using AdvancedAccounting.Modules.Inventory.Services;
using AdvancedAccounting.Modules.CRM.Services;
using AdvancedAccounting.Modules.Reports;
using AdvancedAccounting.Modules.Sales.Repositories;
using AdvancedAccounting.Modules.Sales.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace AdvancedAccounting;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
			});

		builder.Services.AddMauiBlazorWebView();

		var connectionString = new SqliteConnectionStringBuilder
		{
			DataSource = LocalDatabasePaths.DatabasePath,
			Mode = SqliteOpenMode.ReadWriteCreate,
			ForeignKeys = true
		}.ToString();

		builder.Services.AddDbContextFactory<AppDbContext>(options =>
			options.UseSqlite(connectionString));

		builder.Services.AddSingleton<RegionService>();
		builder.Services.AddSingleton<LanguageService>();
		builder.Services.AddSingleton<LayoutService>();
		builder.Services.AddSingleton<PricingService>();
		builder.Services.AddSingleton<LoyaltyService>();
		builder.Services.AddSingleton<
			INotificationService,
			NotificationService>();
		builder.Services.AddScoped<ThemeService>();
		builder.Services.AddSingleton<IWindowService, WindowService>();
		builder.Services.AddSingleton<DataMigrationHelper>();
		builder.Services.AddSingleton<DatabaseInitializationService>();
		builder.Services.AddSingleton<
			IAuditLogRepository,
			SqliteAuditLogRepository>();

		builder.Services.AddTransient<
			IProductRepository,
			SqliteProductRepository>();

		builder.Services.AddTransient<
			IWarehouseRepository,
			SqliteWarehouseRepository>();

		builder.Services.AddTransient<
			IPurchaseInvoiceRepository,
			SqlitePurchaseInvoiceRepository>();

		builder.Services.AddTransient<
			IInvoiceRepository,
			SqliteInvoiceRepository>();

		builder.Services.AddTransient<
			IFinancialRepository,
			SqliteFinancialRepository>();

		builder.Services.AddTransient<
			IPrintService,
			WinPrintService>();

		builder.Services.AddTransient<BarcodeService>();
		builder.Services.AddTransient<
			IFiscalYearService,
			FiscalYearService>();
		builder.Services.AddTransient<
			IFinancialAnalyticsService,
			FinancialAnalyticsService>();
		builder.Services.AddTransient<
			IOperationalExpenseService,
			OperationalExpenseService>();
		builder.Services.AddTransient<
			IReminderService,
			ReminderService>();
		builder.Services.AddTransient<
			IReportQueryService,
			ReportQueryService>();
		builder.Services.AddTransient<FastReportEngine>();
		builder.Services.AddSingleton<ISmsService, DebugSmsService>();
		builder.Services.AddSingleton<IShare>(Share.Default);
		builder.Services.AddSingleton<IShareService, ShareService>();

		builder.Services.AddSingleton<
			IBackupService,
			BackupService>();
		builder.Services.AddSingleton<
			ICloudBackupService,
			CloudBackupService>();

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		var app = builder.Build();

		try
		{
			app.Services
				.GetRequiredService<DatabaseInitializationService>()
				.InitializeAsync()
				.GetAwaiter()
				.GetResult();
		}
		catch (Exception ex)
		{
#if DEBUG
			System.Diagnostics.Debug.WriteLine($"Database initialization error: {ex.Message}");
			System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
#endif
			// Log to file for debugging
			try
			{
				var logPath = Path.Combine(
					FileSystem.AppDataDirectory,
					"app-error.log");
				File.AppendAllText(logPath, 
					$"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Database initialization error: {ex}\n");
			}
			catch { }
			
			throw;
		}

		return app;
	}
}
