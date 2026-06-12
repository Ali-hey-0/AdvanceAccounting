using System.Globalization;
using AdvancedAccounting.Modules.Core.Utils;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class LanguageService
{
    private const string LanguagePreferenceKey =
        "advanced-accounting.language";
    private const string English = "en";
    private const string Persian = "fa";
    private const string Turkish = "tr";
    private const string Arabic = "ar";

    private static readonly IReadOnlyDictionary<string, Translation>
        Translations = BuildTranslations();
    private static readonly IReadOnlyDictionary<string, string>
        TurkishTranslations = BuildTurkishTranslations();
    private static readonly IReadOnlyDictionary<string, string>
        ArabicTranslations = ArabicTranslationCatalog.Build();

    private readonly RegionService _regionService;
    private string _currentLanguage;

    public LanguageService(RegionService regionService)
    {
        _regionService = regionService;
        _currentLanguage = NormalizeLanguage(
            ReadLanguagePreference());
        _regionService.OnRegionChanged += HandleRegionChanged;
    }

    public event Action? OnLanguageChanged;

    public string CurrentLanguage =>
        _currentLanguage;

    public bool IsRtl =>
        CurrentLanguage is Persian or Arabic;

    public string Direction =>
        IsRtl ? "rtl" : "ltr";

    public string FontCssClass =>
        IsRtl
            ? "font-vazir font-sans-fa"
            : "font-inter font-sans-en";

    public string FontFamily =>
        IsRtl ? "Vazirmatn" : "Inter";

    public string CurrencySymbol =>
        _regionService.CurrencySymbol;

    public string CalendarType =>
        _regionService.CalendarType;

    public CultureInfo Culture =>
        CultureInfo.GetCultureInfo(CurrentLanguage switch
        {
            Persian => "fa-IR",
            Turkish => "tr-TR",
            Arabic => "ar-SA",
            _ => "en-US"
        });

    public string T(string key)
    {
        if (RefactoringTranslationCatalog.TryGet(
                key,
                CurrentLanguage,
                out var refactoringTranslation))
        {
            return refactoringTranslation;
        }

        if (CommercializationTranslationCatalog.TryGet(
                key,
                CurrentLanguage,
                out var commercializationTranslation))
        {
            return commercializationTranslation;
        }

        if (ProductionTranslationCatalog.TryGet(
                key,
                CurrentLanguage,
                out var productionTranslation))
        {
            return productionTranslation;
        }

        if (VisualTranslationCatalog.TryGet(
                key,
                CurrentLanguage,
                out var visualTranslation))
        {
            return visualTranslation;
        }

        if (SecurityTranslationCatalog.TryGet(
                key,
                CurrentLanguage,
                out var securityTranslation))
        {
            return securityTranslation;
        }

        if (EnterpriseTranslationCatalog.TryGet(
                key,
                CurrentLanguage,
                out var enterpriseTranslation))
        {
            return enterpriseTranslation;
        }

        if (!Translations.TryGetValue(key, out var translation))
        {
            return key;
        }

        if (CurrentLanguage == Turkish &&
            TurkishTranslations.TryGetValue(key, out var turkish))
        {
            return turkish;
        }

        if (CurrentLanguage == Arabic &&
            ArabicTranslations.TryGetValue(key, out var arabic))
        {
            return arabic;
        }

        return CurrentLanguage == Persian
            ? translation.Fa
            : translation.En;
    }

    public Task ToggleLanguageAsync()
    {
        return SetLanguageAsync(CurrentLanguage switch
        {
            English => Persian,
            Persian => Turkish,
            Turkish => Arabic,
            _ => English
        });
    }

    public Task SetLanguageAsync(string language)
    {
        var normalizedLanguage = NormalizeLanguage(language);

        if (_currentLanguage == normalizedLanguage)
        {
            return Task.CompletedTask;
        }

        try
        {
            Preferences.Default.Set(
                LanguagePreferenceKey,
                normalizedLanguage);
        }
        catch
        {
        }

        _currentLanguage = normalizedLanguage;
        OnLanguageChanged?.Invoke();
        return Task.CompletedTask;
    }

    public string FormatCurrency(decimal value)
    {
        var convertedValue =
            _regionService.ConvertFromBase(value);
        var format =
            $"N{_regionService.CurrencyDecimalDigits}";
        var isNegative = convertedValue < 0;
        var formattedValue = Math.Abs(convertedValue)
            .ToString(format, Culture)
            .ToLocalizedDigits(CurrentLanguage);
        var localizedValue = _regionService.CurrencySymbolBeforeAmount
            ? $"{_regionService.CurrencySymbol}{formattedValue}"
            : $"{formattedValue} {_regionService.CurrencySymbol}";

        return isNegative
            ? $"-{localizedValue}"
            : localizedValue;
    }

    public string FormatNumber(decimal value, string format = "N2")
    {
        return value
            .ToString(format, Culture)
            .ToLocalizedDigits(CurrentLanguage);
    }

    public string FormatNumber(double value, string format = "N2")
    {
        return value
            .ToString(format, Culture)
            .ToLocalizedDigits(CurrentLanguage);
    }

    public decimal ConvertCurrencyFromBase(decimal value)
    {
        return _regionService.ConvertFromBase(value);
    }

    public decimal ConvertCurrencyToBase(decimal value)
    {
        return _regionService.ConvertToBase(value);
    }

    public string FormatCurrencyInput(decimal baseValue)
    {
        return ConvertCurrencyFromBase(baseValue).ToString(
            "0.############################",
            CultureInfo.InvariantCulture);
    }

    public bool TryParseCurrencyInput(
        string? input,
        out decimal baseValue)
    {
        baseValue = 0m;

        if (!decimal.TryParse(
                input?.Trim().ToAsciiDigits(),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var displayValue) &&
            !decimal.TryParse(
                input?.Trim().ToAsciiDigits(),
                NumberStyles.Number,
                Culture,
                out displayValue))
        {
            return false;
        }

        baseValue = ConvertCurrencyToBase(displayValue);
        return true;
    }

    public string LocalizeKnownValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Trim();

        return normalized.Equals(
                   "Main Warehouse",
                   StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains(
                   "انبار مرکزی",
                   StringComparison.Ordinal)
            ? T("MainWarehouse")
            : normalized;
    }

    public string FormatDate(DateTime value, string format = "yyyy/MM/dd")
    {
        var dateFormat = GetDateFormat(format);
        var dateText = value.ToLocalizedDate(
            CurrentLanguage,
            _regionService.CalendarType,
            dateFormat);

        if (!format.Contains('H') &&
            !format.Contains('h') &&
            !format.Contains('m') &&
            !format.Contains('s'))
        {
            return dateText;
        }

        var timeFormat = format.Contains(
            "ss",
            StringComparison.Ordinal)
            ? "HH:mm:ss"
            : "HH:mm";
        var timeText = value
            .ToString(timeFormat, CultureInfo.InvariantCulture)
            .ToLocalizedDigits(CurrentLanguage);

        return $"{dateText} {timeText}";
    }

    public string FormatDateInput(DateTime value)
    {
        if (CurrentLanguage == Persian ||
            string.Equals(
                _regionService.CalendarType,
                "Jalali",
                StringComparison.OrdinalIgnoreCase))
        {
            return value.ToLocalizedDate(
                CurrentLanguage,
                _regionService.CalendarType,
                "yyyy/MM/dd");
        }

        return value.ToString(
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture);
    }

    public bool TryParseDateInput(
        string? input,
        out DateTime value)
    {
        return LocalizationExtensions.TryParseLocalizedDate(
            input,
            CurrentLanguage,
            _regionService.CalendarType,
            out value);
    }

    private void HandleRegionChanged()
    {
        OnLanguageChanged?.Invoke();
    }

    private static string ReadLanguagePreference()
    {
        try
        {
            return Preferences.Default.Get(
                LanguagePreferenceKey,
                English);
        }
        catch
        {
            return English;
        }
    }

    private static string GetDateFormat(string format)
    {
        if (format.StartsWith(
                "MM/dd",
                StringComparison.Ordinal))
        {
            return "MM/dd";
        }

        if (format.StartsWith(
                "dd/MM",
                StringComparison.Ordinal))
        {
            return "dd/MM";
        }

        if (format.StartsWith(
                "yyyy/MM",
                StringComparison.Ordinal) &&
            !format.StartsWith(
                "yyyy/MM/dd",
                StringComparison.Ordinal))
        {
            return "yyyy/MM";
        }

        return "yyyy/MM/dd";
    }

    private static string NormalizeLanguage(string? language)
    {
        if (string.Equals(
                language,
                Persian,
                StringComparison.OrdinalIgnoreCase))
        {
            return Persian;
        }

        if (string.Equals(
                language,
                Turkish,
                StringComparison.OrdinalIgnoreCase))
        {
            return Turkish;
        }

        return string.Equals(
                language,
                Arabic,
                StringComparison.OrdinalIgnoreCase)
            ? Arabic
            : English;
    }

    private static IReadOnlyDictionary<string, Translation>
        BuildTranslations()
    {
        return new Dictionary<string, Translation>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["AppName"] = new("Advanced Accounting ERP", "سامانه حسابداری پیشرفته"),
            ["OfflineWorkspace"] = new("Offline financial workspace", "محیط مالی آفلاین"),
            ["Dashboard"] = new("Dashboard", "داشبورد"),
            ["Inventory"] = new("Inventory", "انبار"),
            ["SalesInvoices"] = new("Sales & Invoices", "فروش و فاکتورها"),
            ["Reports"] = new("Reports", "گزارش‌ها"),
            ["BackupSettings"] = new("Backup & Settings", "پشتیبان‌گیری و تنظیمات"),
            ["Workspace"] = new("Workspace", "فضای کاری"),
            ["LocalDatabase"] = new("Local database", "پایگاه داده محلی"),
            ["OfflineReady"] = new("Offline and ready", "آفلاین و آماده"),
            ["LocalDate"] = new("Local date", "تاریخ محلی"),
            ["ToggleTheme"] = new("Toggle color theme", "تغییر پوسته رنگی"),
            ["ToggleLanguage"] = new("Switch language", "تغییر زبان"),
            ["FinancialOverview"] = new("Financial overview", "نمای کلی مالی"),
            ["DashboardSubtitle"] = new(
                "Live sales, profit, payment, and inventory indicators.",
                "نمای زنده فروش، سود، پرداخت‌ها و وضعیت انبار."),
            ["Refresh"] = new("Refresh", "به‌روزرسانی"),
            ["Loading"] = new("Loading...", "در حال بارگذاری..."),
            ["StartingApplication"] = new(
                "Preparing the application",
                "در حال آماده‌سازی برنامه"),
            ["StartingApplicationDescription"] = new(
                "The local database is being validated and prepared. The window remains responsive during this operation.",
                "پایگاه داده محلی در حال بررسی و آماده‌سازی است. پنجره در طول این عملیات پاسخ‌گو باقی می‌ماند."),
            ["StartupRecoveryTitle"] = new(
                "Database initialization failed",
                "راه‌اندازی پایگاه داده ناموفق بود"),
            ["StartupRecoveryMessage"] = new(
                "The local database could not be prepared. Review the diagnostic log before continuing.",
                "پایگاه داده محلی آماده نشد. پیش از ادامه، گزارش خطا را بررسی کنید."),
            ["RecoveryMode"] = new(
                "The application is in recovery mode.",
                "برنامه در حالت بازیابی قرار دارد."),
            ["DiagnosticLog"] = new(
                "Diagnostic log",
                "گزارش خطا"),
            ["DashboardLoadError"] = new(
                "Dashboard data could not be loaded.",
                "اطلاعات داشبورد بارگذاری نشد."),
            ["TodaysSales"] = new("Today's Sales", "فروش امروز"),
            ["TodaysProfit"] = new("Today's Profit", "سود امروز"),
            ["TodaysSalesNote"] = new("Sales recorded today", "فروش ثبت‌شده امروز"),
            ["TodaysProfitNote"] = new(
                "Gross margin after invoice discounts",
                "حاشیه سود پس از تخفیف فاکتور"),
            ["StockPurchaseValue"] = new(
                "Total Stock Value (Purchase)",
                "ارزش خرید موجودی"),
            ["StockPurchaseNote"] = new(
                "Working capital held in inventory",
                "سرمایه در گردش انبار"),
            ["PotentialGrossProfit"] = new(
                "Potential Gross Profit",
                "سود ناخالص احتمالی"),
            ["PotentialGrossProfitNote"] = new(
                "Potential profit in current stock",
                "سود احتمالی موجودی فعلی"),
            ["PaymentBreakdown"] = new("Payment Breakdown", "تفکیک پرداخت‌ها"),
            ["RecordedBalances"] = new(
                "All recorded non-voided invoice balances",
                "مانده فاکتورهای ثبت‌شده و باطل‌نشده"),
            ["Cash"] = new("Cash", "نقدی"),
            ["Card"] = new("Card", "کارت"),
            ["Credit"] = new("Credit", "اعتباری"),
            ["RevenueSnapshot"] = new("Revenue Snapshot", "خلاصه درآمد"),
            ["PipelineSummary"] = new(
                "Current sales pipeline summary",
                "خلاصه وضعیت جاری فروش"),
            ["TotalRevenue"] = new("Total Revenue", "کل فروش"),
            ["PotentialRetailValue"] = new(
                "Potential Retail Value",
                "ارزش فروش احتمالی"),
            ["ProductsTracked"] = new("Products Tracked", "تعداد کالاها"),
            ["TopSellingProducts"] = new(
                "Top-Selling Products",
                "پرفروش‌ترین کالاها"),
            ["TopSellingSubtitle"] = new(
                "Ranked by sold quantity across non-voided invoices.",
                "رتبه‌بندی بر اساس تعداد فروش فاکتورهای باطل‌نشده."),
            ["NoSalesProducts"] = new(
                "No product sales have been recorded yet.",
                "هنوز فروشی برای کالاها ثبت نشده است."),
            ["Product"] = new("Product", "کالا"),
            ["QuantitySold"] = new("Quantity Sold", "تعداد فروخته‌شده"),
            ["NetProfit"] = new("Net Profit", "سود خالص"),
            ["LowStockAlert"] = new("Low Stock Alert", "هشدار کمبود موجودی"),
            ["LowStockSubtitle"] = new(
                "Products with five units or fewer remaining.",
                "کالاهایی با موجودی پنج واحد یا کمتر."),
            ["AllWellStocked"] = new(
                "All products are well-stocked",
                "موجودی همه کالاها مناسب است"),
            ["NoLowStock"] = new(
                "No product is currently at or below the alert threshold.",
                "هیچ کالایی در محدوده هشدار موجودی نیست."),
            ["SKU"] = new("SKU", "کد کالا"),
            ["Stock"] = new("Stock", "موجودی"),
            ["Unit"] = new("Unit", "واحد"),
            ["RetailPrice"] = new("Retail Price", "قیمت فروش"),
            ["InventoryModule"] = new("Inventory module", "ماژول انبار"),
            ["InventoryManagement"] = new(
                "Inventory Management",
                "مدیریت انبار"),
            ["InventorySubtitle"] = new(
                "Manage products, pricing, units, and current stock levels.",
                "مدیریت کالاها، قیمت‌ها، واحدها و موجودی فعلی."),
            ["AddProduct"] = new("Add Product", "افزودن کالا"),
            ["SavedSuccessfully"] = new(
                "Saved successfully.",
                "با موفقیت ذخیره شد."),
            ["InventoryOperationFailed"] = new(
                "Inventory operation failed.",
                "عملیات انبار انجام نشد."),
            ["SearchProductPlaceholder"] = new(
                "Search by product name, SKU, or barcode...",
                "جستجو بر اساس نام، کد یا بارکد کالا..."),
            ["ProductsCount"] = new("{0} product(s)", "{0} کالا"),
            ["RefreshList"] = new("Refresh list", "به‌روزرسانی فهرست"),
            ["LoadingInventory"] = new(
                "Loading inventory...",
                "در حال بارگذاری انبار..."),
            ["NoProducts"] = new(
                "No products have been added",
                "هنوز کالایی اضافه نشده است"),
            ["NoSearchResults"] = new(
                "No products match this search",
                "کالایی مطابق جستجو پیدا نشد"),
            ["CreateFirstProduct"] = new(
                "Create the first product to start tracking inventory.",
                "برای شروع مدیریت انبار، اولین کالا را ایجاد کنید."),
            ["TryDifferentSearch"] = new(
                "Try a different product name, SKU, or barcode.",
                "نام، کد یا بارکد کالای دیگری جستجو کنید."),
            ["AddFirstProduct"] = new(
                "Add first product",
                "افزودن اولین کالا"),
            ["PurchasePrice"] = new("Purchase Price", "قیمت خرید"),
            ["Status"] = new("Status", "وضعیت"),
            ["Actions"] = new("Actions", "عملیات"),
            ["Active"] = new("Active", "فعال"),
            ["Inactive"] = new("Inactive", "غیرفعال"),
            ["Edit"] = new("Edit", "ویرایش"),
            ["Delete"] = new("Delete", "حذف"),
            ["EditProductTitle"] = new(
                "Edit product and stock",
                "ویرایش کالا و موجودی"),
            ["DeleteProductTitle"] = new("Delete product", "حذف کالا"),
            ["NewInventoryItem"] = new(
                "New inventory item",
                "کالای جدید انبار"),
            ["UpdateInventoryItem"] = new(
                "Update inventory item",
                "ویرایش کالای انبار"),
            ["EditProduct"] = new("Edit Product", "ویرایش کالا"),
            ["CloseModal"] = new("Close modal", "بستن پنجره"),
            ["ProductName"] = new("Product Name", "نام کالا"),
            ["UnitPlaceholder"] = new(
                "Piece, Kg, Meter...",
                "عدد، کیلوگرم، متر..."),
            ["CurrentStock"] = new("Current Stock", "موجودی فعلی"),
            ["StockEditHelp"] = new(
                "Editing this value directly updates the current stock snapshot.",
                "ویرایش این مقدار، موجودی فعلی کالا را مستقیماً تغییر می‌دهد."),
            ["Description"] = new("Description", "توضیحات"),
            ["ActiveProduct"] = new("Active product", "کالای فعال"),
            ["InactiveHistoryNote"] = new(
                "Inactive products remain in historical records.",
                "کالاهای غیرفعال در سوابق تاریخی باقی می‌مانند."),
            ["Cancel"] = new("Cancel", "انصراف"),
            ["Saving"] = new("Saving...", "در حال ذخیره..."),
            ["SaveProduct"] = new("Save Product", "ذخیره کالا"),
            ["DeleteProductQuestion"] = new(
                "Delete product?",
                "کالا حذف شود؟"),
            ["SoftDeleteDescription"] = new(
                "{0} will be soft-deleted. Historical invoice data remains intact.",
                "{0} به‌صورت نرم حذف می‌شود و سوابق فاکتورها باقی می‌ماند."),
            ["Deleting"] = new("Deleting...", "در حال حذف..."),
            ["DeleteProduct"] = new("Delete Product", "حذف کالا"),
            ["ProductAdded"] = new(
                "{0} was added to inventory.",
                "{0} به انبار اضافه شد."),
            ["ProductUpdated"] = new("{0} was updated.", "{0} به‌روزرسانی شد."),
            ["ProductRemoved"] = new(
                "{0} was removed from inventory.",
                "{0} از فهرست انبار حذف شد."),
            ["PointOfSale"] = new("Point of sale", "نقطه فروش"),
            ["CreateSalesInvoice"] = new(
                "Create Sales Invoice",
                "صدور فاکتور فروش"),
            ["SalesSubtitle"] = new(
                "Search inventory, build the invoice, and commit stock changes atomically.",
                "کالاها را انتخاب و فاکتور و تغییر موجودی را یکپارچه ثبت کنید."),
            ["ClearInvoice"] = new("Clear Invoice", "پاک‌کردن فاکتور"),
            ["InvoiceSaved"] = new(
                "Invoice saved successfully.",
                "فاکتور با موفقیت ذخیره شد."),
            ["InvoiceSavedMessage"] = new(
                "Invoice {0} was saved and stock was updated.",
                "فاکتور {0} ذخیره و موجودی به‌روزرسانی شد."),
            ["InvoiceSaveFailed"] = new(
                "Invoice could not be saved.",
                "فاکتور ذخیره نشد."),
            ["AddProducts"] = new("Add Products", "افزودن کالاها"),
            ["SearchNameSku"] = new(
                "Search by product name, SKU, or barcode.",
                "جستجو بر اساس نام، کد یا بارکد کالا."),
            ["StartTypingProduct"] = new(
                "Start typing a product name, SKU, or barcode...",
                "نام، کد یا بارکد کالا را وارد کنید..."),
            ["NoAvailableProduct"] = new(
                "No available product matches this search.",
                "کالای موجودی مطابق جستجو پیدا نشد."),
            ["ProductOutOfStock"] = new(
                "{0} is out of stock.",
                "موجودی {0} تمام شده است."),
            ["Available"] = new("available", "موجود"),
            ["InvoiceItems"] = new("Invoice Items", "اقلام فاکتور"),
            ["QuantityLimit"] = new(
                "Quantities cannot exceed available stock.",
                "تعداد نمی‌تواند از موجودی بیشتر باشد."),
            ["LoadingProducts"] = new(
                "Loading products...",
                "در حال بارگذاری کالاها..."),
            ["InvoiceEmpty"] = new("Invoice is empty", "فاکتور خالی است"),
            ["InvoiceEmptyHelp"] = new(
                "Search and select products to create the active invoice.",
                "برای ساخت فاکتور، کالاها را جستجو و انتخاب کنید."),
            ["AvailableStock"] = new("Available", "موجودی قابل فروش"),
            ["Quantity"] = new("Quantity", "تعداد"),
            ["UnitPrice"] = new("Unit Price", "قیمت واحد"),
            ["LineTotal"] = new("Line Total", "جمع ردیف"),
            ["RemoveLine"] = new("Remove line", "حذف ردیف"),
            ["Checkout"] = new("Checkout", "تسویه"),
            ["CustomerPaymentDetails"] = new(
                "Customer and payment details.",
                "مشخصات مشتری و پرداخت."),
            ["CustomerName"] = new("Customer Name", "نام مشتری"),
            ["CustomerNamePlaceholder"] = new(
                "Enter customer name",
                "نام مشتری را وارد کنید"),
            ["PaymentType"] = new("Payment Type", "نوع پرداخت"),
            ["InvoiceStatus"] = new("Invoice Status", "وضعیت فاکتور"),
            ["Settled"] = new("Settled", "تسویه‌شده"),
            ["Pending"] = new("Pending", "در انتظار پرداخت"),
            ["Voided"] = new("Voided", "باطل‌شده"),
            ["DiscountAmount"] = new("Discount Amount", "مبلغ تخفیف"),
            ["TaxRate"] = new("Tax / VAT (%)", "مالیات / ارزش افزوده (درصد)"),
            ["TaxAmount"] = new("Tax Amount", "مبلغ مالیات"),
            ["ShippingCost"] = new(
                "Shipping / Logistics Charge",
                "هزینه حمل دریافتی"),
            ["OverheadCost"] = new(
                "Internal Overhead Cost",
                "هزینه سربار داخلی"),
            ["OverheadHelp"] = new(
                "Used in profit calculation and not charged to the customer.",
                "در محاسبه سود کسر می‌شود و از مشتری دریافت نمی‌شود."),
            ["DiscountValidation"] = new(
                "Discount must be between zero and the invoice total.",
                "تخفیف باید بین صفر و جمع فاکتور باشد."),
            ["CustomerRequired"] = new(
                "Customer name is required.",
                "نام مشتری الزامی است."),
            ["AddAtLeastOneProduct"] = new(
                "Add at least one product before checkout.",
                "پیش از تسویه حداقل یک کالا اضافه کنید."),
            ["CorrectInvoiceLines"] = new(
                "Correct invalid invoice quantities or prices.",
                "تعداد یا قیمت نامعتبر ردیف‌های فاکتور را اصلاح کنید."),
            ["ValidQuantity"] = new(
                "Enter a valid quantity.",
                "تعداد معتبر وارد کنید."),
            ["QuantityPositive"] = new(
                "Quantity must be greater than zero.",
                "تعداد باید بیشتر از صفر باشد."),
            ["OnlyStockAvailable"] = new(
                "Only {0} {1} available.",
                "فقط {0} {1} موجود است."),
            ["ValidUnitPrice"] = new(
                "Enter a valid unit price.",
                "قیمت واحد معتبر وارد کنید."),
            ["UnitPriceNonNegative"] = new(
                "Unit price cannot be negative.",
                "قیمت واحد نمی‌تواند منفی باشد."),
            ["ValidDiscount"] = new(
                "Enter a valid discount amount.",
                "مبلغ تخفیف معتبر وارد کنید."),
            ["ValidTaxRate"] = new(
                "Tax rate must be between zero and 100.",
                "نرخ مالیات باید بین صفر و ۱۰۰ باشد."),
            ["ValidShippingCost"] = new(
                "Enter a valid non-negative shipping charge.",
                "هزینه حمل معتبر و غیرمنفی وارد کنید."),
            ["ValidOverheadCost"] = new(
                "Enter a valid non-negative overhead cost.",
                "هزینه سربار معتبر و غیرمنفی وارد کنید."),
            ["Subtotal"] = new("Subtotal", "جمع اقلام"),
            ["Discount"] = new("Discount", "تخفیف"),
            ["Shipping"] = new("Shipping", "حمل"),
            ["FinalAmount"] = new("Final Amount", "مبلغ نهایی"),
            ["SaveInvoice"] = new("Save Invoice", "ذخیره فاکتور"),
            ["SavingInvoice"] = new(
                "Saving Invoice...",
                "در حال ذخیره فاکتور..."),
            ["AtomicInvoiceNote"] = new(
                "Invoice, audit entry, line items, and stock changes commit in one database transaction.",
                "فاکتور، گزارش ممیزی، اقلام و تغییر موجودی در یک تراکنش ثبت می‌شوند."),
            ["FinancialAnalytics"] = new("Financial analytics", "تحلیل مالی"),
            ["SalesProfitReports"] = new(
                "Sales & Profit Reports",
                "گزارش فروش و سود"),
            ["ReportsSubtitle"] = new(
                "Review revenue, historical profit, discounts, and invoice activity.",
                "درآمد، سود تاریخی، تخفیف‌ها و گردش فاکتورها را بررسی کنید."),
            ["StartDate"] = new("Start Date", "تاریخ شروع"),
            ["EndDate"] = new("End Date", "تاریخ پایان"),
            ["ApplyDateRange"] = new("Apply Date Range", "اعمال بازه"),
            ["ReportLoadError"] = new(
                "Report could not be loaded.",
                "گزارش بارگذاری نشد."),
            ["TotalSalesRangeNote"] = new(
                "Non-voided sales in the selected period",
                "فروش باطل‌نشده در بازه انتخابی"),
            ["HistoricalProfitNote"] = new(
                "Historical margin after discounts and overhead",
                "حاشیه تاریخی پس از تخفیف و سربار"),
            ["TotalDiscounts"] = new("Total Discounts", "کل تخفیف‌ها"),
            ["DiscountsNote"] = new(
                "Discounts on non-voided invoices",
                "تخفیف فاکتورهای باطل‌نشده"),
            ["InvoicesIssued"] = new("Invoices Issued", "فاکتورهای صادرشده"),
            ["TransactionsPeriod"] = new(
                "Number of non-voided transactions in this period",
                "تعداد تراکنش‌های باطل‌نشده بازه"),
            ["TransactionLedger"] = new(
                "Transaction Ledger",
                "دفتر گردش فاکتورها"),
            ["InvoicesFromTo"] = new(
                "Invoices from {0} through {1}.",
                "فاکتورها از {0} تا {1}."),
            ["LoadingReport"] = new(
                "Loading financial report...",
                "در حال بارگذاری گزارش مالی..."),
            ["NoInvoicesRange"] = new(
                "No invoices in this date range",
                "در این بازه فاکتوری وجود ندارد"),
            ["SelectOtherPeriod"] = new(
                "Select another period or create a sales invoice first.",
                "بازه دیگری انتخاب کنید یا ابتدا فاکتور فروش بسازید."),
            ["Invoice"] = new("Invoice", "فاکتور"),
            ["Date"] = new("Date", "تاریخ"),
            ["Customer"] = new("Customer", "مشتری"),
            ["Payment"] = new("Payment", "پرداخت"),
            ["Items"] = new("Items", "اقلام"),
            ["Tax"] = new("Tax", "مالیات"),
            ["OfflineDataSafety"] = new(
                "Offline data safety",
                "ایمنی اطلاعات آفلاین"),
            ["BackupRestore"] = new("Backup & Restore", "پشتیبان‌گیری و بازیابی"),
            ["BackupSubtitle"] = new(
                "Export a consistent SQLite backup or restore a validated database file.",
                "نسخه پشتیبان سازگار بسازید یا پایگاه داده معتبر را بازیابی کنید."),
            ["OperationCompleted"] = new(
                "Operation completed.",
                "عملیات با موفقیت انجام شد."),
            ["BackupFailed"] = new(
                "Backup operation failed.",
                "عملیات پشتیبان‌گیری انجام نشد."),
            ["ExportBackup"] = new("Export Backup", "خروجی نسخه پشتیبان"),
            ["ExportBackupDescription"] = new(
                "Creates a consistent database snapshot without copying an active WAL file.",
                "یک تصویر سازگار از پایگاه داده بدون کپی مستقیم فایل WAL ایجاد می‌کند."),
            ["TargetPath"] = new("Target Path", "مسیر مقصد"),
            ["Working"] = new("Working...", "در حال انجام..."),
            ["ImportBackup"] = new("Import Backup", "بازیابی نسخه پشتیبان"),
            ["ImportBackupDescription"] = new(
                "Replaces the active local database after integrity validation.",
                "پس از اعتبارسنجی، پایگاه داده محلی را جایگزین می‌کند."),
            ["Important"] = new("Important", "مهم"),
            ["RestoreWarning"] = new(
                "Current local data will be replaced. Restart the app after restore.",
                "اطلاعات فعلی جایگزین می‌شود. پس از بازیابی برنامه را دوباره اجرا کنید."),
            ["RestoreConfirmation"] = new(
                "I understand the current database will be replaced.",
                "می‌دانم پایگاه داده فعلی جایگزین خواهد شد."),
            ["RollbackCopyNote"] = new(
                "A rollback copy is kept during the restore operation.",
                "هنگام بازیابی یک نسخه بازگشت موقت نگهداری می‌شود."),
            ["ChooseBackupRestore"] = new(
                "Choose Backup & Restore",
                "انتخاب و بازیابی نسخه پشتیبان"),
            ["ActiveDatabaseLocation"] = new(
                "Active Database Location",
                "مسیر پایگاه داده فعال"),
            ["DatabaseLocationDescription"] = new(
                "The application reads and writes this local SQLite file.",
                "برنامه اطلاعات را در این فایل SQLite محلی می‌خواند و می‌نویسد."),
            ["SelectBackupFile"] = new(
                "Select an AdvancedAccounting SQLite backup",
                "نسخه پشتیبان SQLite را انتخاب کنید"),
            ["BackupExported"] = new(
                "Backup exported to: {0}",
                "نسخه پشتیبان در این مسیر ذخیره شد: {0}"),
            ["BackupRestored"] = new(
                "Backup restored successfully. Restart the app before continuing data entry.",
                "نسخه پشتیبان بازیابی شد. پیش از ادامه ثبت اطلاعات، برنامه را دوباره اجرا کنید."),
            ["Warehouse"] = new("Warehouse", "انبار"),
            ["SourceWarehouse"] = new("Source Warehouse", "انبار مبدا"),
            ["SelectWarehouse"] = new("Select a warehouse", "یک انبار انتخاب کنید"),
            ["WarehouseRequired"] = new(
                "Select a source warehouse before checkout.",
                "پیش از تسویه، انبار مبدا را انتخاب کنید."),
            ["PriceTier"] = new("Price Tier", "سطح قیمت"),
            ["RetailTier"] = new("Retail", "خرده‌فروشی"),
            ["WholesaleTier"] = new("Wholesale", "عمده‌فروشی"),
            ["PartnerTier"] = new("Partner", "همکار"),
            ["WholesalePrice"] = new("Wholesale Price", "قیمت عمده"),
            ["PartnerPrice"] = new("Partner Price", "قیمت همکار"),
            ["Barcodes"] = new("Barcodes", "بارکدها"),
            ["BarcodesPlaceholder"] = new(
                "Separate multiple barcodes with commas or new lines.",
                "بارکدها را با ویرگول یا خط جدید جدا کنید."),
            ["InitialWarehouse"] = new("Initial Warehouse", "انبار اولیه"),
            ["InitialStock"] = new("Initial Stock", "موجودی اولیه"),
            ["StockManagedPerWarehouse"] = new(
                "Stock is managed per warehouse. Use stock transfers for later adjustments.",
                "موجودی به تفکیک انبار مدیریت می‌شود. برای تغییرات بعدی از انتقال موجودی استفاده کنید."),
            ["TotalStock"] = new("Total Stock", "مجموع موجودی"),
            ["LineDiscount"] = new("Line Discount", "تخفیف ردیف"),
            ["LineTax"] = new("Line Tax", "مالیات ردیف"),
            ["LineDiscountValidation"] = new(
                "Line discount cannot exceed the gross line amount.",
                "تخفیف ردیف نمی‌تواند از مبلغ ناخالص ردیف بیشتر باشد."),
            ["LineTaxValidation"] = new(
                "Line tax must be a non-negative amount.",
                "مالیات ردیف باید مبلغی غیرمنفی باشد."),
            ["UpcomingCheques"] = new("Upcoming Due Cheques", "چک‌های نزدیک به سررسید"),
            ["UpcomingChequesSubtitle"] = new(
                "Registered cheques due during the next 30 days.",
                "چک‌های ثبت‌شده با سررسید سی روز آینده."),
            ["NoUpcomingCheques"] = new(
                "No registered cheque is due in the next 30 days.",
                "هیچ چک ثبت‌شده‌ای در سی روز آینده سررسید نمی‌شود."),
            ["ChequeNumber"] = new("Cheque Number", "شماره چک"),
            ["BankName"] = new("Bank", "بانک"),
            ["Amount"] = new("Amount", "مبلغ"),
            ["DueDate"] = new("Due Date", "تاریخ سررسید"),
            ["ChequeType"] = new("Cheque Type", "نوع چک"),
            ["Incoming"] = new("Incoming", "دریافتی"),
            ["Outgoing"] = new("Outgoing", "پرداختی"),
            ["Registered"] = new("Registered", "ثبت‌شده"),
            ["Passed"] = new("Passed", "پاس‌شده"),
            ["Bounced"] = new("Bounced", "برگشتی"),
            ["OperationFailed"] = new("Operation failed", "عملیات انجام نشد"),
            ["WindowControls"] = new("Window Controls", "کنترل پنجره"),
            ["WindowControlsDescription"] = new(
                "Switch between full-screen POS, maximized, minimized, and centered window modes.",
                "بین حالت تمام‌صفحه فروش، بیشینه، کمینه و پنجره مرکزی جابه‌جا شوید."),
            ["ToggleFullScreen"] = new("Toggle Full Screen", "تغییر حالت تمام‌صفحه"),
            ["MinimizeWindow"] = new("Minimize", "کمینه‌کردن"),
            ["MaximizeWindow"] = new("Maximize", "بیشینه‌کردن"),
            ["RestoreWindow"] = new("Normal Window", "پنجره عادی"),
            ["CloseWindow"] = new("Close", "بستن"),
            ["SelectLanguage"] = new("Select language", "انتخاب زبان"),
            ["RegionalConfiguration"] = new(
                "Regional Configuration",
                "پیکربندی منطقه‌ای"),
            ["RegionalConfigurationDescription"] = new(
                "Selecting a region updates language, currency, calendar, direction, and typography together.",
                "انتخاب منطقه، زبان، ارز، تقویم، جهت و تایپوگرافی را هم‌زمان تغییر می‌دهد."),
            ["Iran"] = new("Iran", "ایران"),
            ["Usa"] = new("USA / International", "آمریکا / بین‌المللی"),
            ["Turkey"] = new("Turkey", "ترکیه"),
            ["SaudiArabia"] = new("Saudi Arabia", "عربستان سعودی"),
            ["ActiveRegion"] = new("Active region", "منطقه فعال"),
            ["RegionUpdated"] = new(
                "Regional settings updated.",
                "تنظیمات منطقه‌ای به‌روزرسانی شد."),
            ["Currency"] = new("Currency", "ارز"),
            ["Calendar"] = new("Calendar", "تقویم"),
            ["Direction"] = new("Direction", "جهت"),
            ["Typography"] = new("Typography", "تایپوگرافی"),
            ["Rtl"] = new("Right to left", "راست به چپ"),
            ["Ltr"] = new("Left to right", "چپ به راست"),
            ["Gregorian"] = new("Gregorian", "میلادی"),
            ["Jalali"] = new("Solar Hijri", "هجری شمسی"),
            ["Hijri"] = new("Hijri", "هجری قمری"),
            ["RegionChangeFailed"] = new(
                "Regional settings could not be updated.",
                "تنظیمات منطقه‌ای به‌روزرسانی نشد."),
            ["CollapseSidebar"] = new(
                "Collapse sidebar",
                "جمع‌کردن نوار کناری"),
            ["ExpandSidebar"] = new(
                "Expand sidebar",
                "بازکردن نوار کناری"),
            ["ThemeGallery"] = new(
                "Theme Gallery",
                "گالری پوسته‌ها"),
            ["ThemeGalleryDescription"] = new(
                "Apply a marketplace-ready visual preset across the complete ERP workspace.",
                "یک پوسته آماده بازار را روی تمام محیط سامانه اعمال کنید."),
            ["ActiveTheme"] = new(
                "Active theme",
                "پوسته فعال"),
            ["ThemeApplied"] = new(
                "Theme applied successfully.",
                "پوسته با موفقیت اعمال شد."),
            ["ThemeApplyFailed"] = new(
                "Theme could not be applied.",
                "پوسته اعمال نشد."),
            ["ThemeLight"] = new("Light", "روشن"),
            ["ThemeDark"] = new("Dark", "تیره"),
            ["ThemeMidnight"] = new("Midnight", "نیمه‌شب"),
            ["ThemeEmerald"] = new("Emerald", "زمردی"),
            ["ThemeSunset"] = new("Sunset", "غروب"),
            ["FreeTheme"] = new("Included", "رایگان"),
            ["PremiumTheme"] = new("Premium", "ویژه"),
            ["CommandPalette"] = new("Command Palette", "فرمان‌های سریع"),
            ["CommandPalettePlaceholder"] = new(
                "Search actions, products, SKU, or barcode...",
                "جستجوی عملیات، کالا، کد یا بارکد..."),
            ["QuickActions"] = new("Quick Actions", "عملیات سریع"),
            ["SearchResults"] = new("Search Results", "نتایج جستجو"),
            ["NoCommandResults"] = new(
                "No matching command or product",
                "فرمان یا کالای مطابقی پیدا نشد"),
            ["SearchProductsAndActions"] = new(
                "Try a product name, SKU, barcode, or system action.",
                "نام کالا، کد، بارکد یا یک عملیات سیستمی را وارد کنید."),
            ["KeyboardShortcut"] = new("open palette", "بازکردن فرمان‌ها"),
            ["Navigate"] = new("navigate", "جابجایی"),
            ["Open"] = new("open", "بازکردن"),
            ["OpenDashboard"] = new("Open Dashboard", "بازکردن داشبورد"),
            ["NewInvoice"] = new("New Invoice", "فاکتور جدید"),
            ["OpenInventory"] = new("Open Inventory", "بازکردن انبار"),
            ["OpenReports"] = new("Open Reports", "بازکردن گزارش‌ها"),
            ["OpenSettings"] = new("Open Settings", "بازکردن تنظیمات"),
            ["WindowActionCompleted"] = new(
                "Window mode updated.",
                "حالت پنجره به‌روزرسانی شد."),
            ["PrintInvoice"] = new("Sales Invoice", "فاکتور فروش"),
            ["SaveAndPrint"] = new("Save & Print", "ذخیره و چاپ"),
            ["PrintFormat"] = new("Print Format", "قالب چاپ"),
            ["Thermal58"] = new("Thermal 58 mm", "حرارتی ۵۸ میلی‌متر"),
            ["Thermal80"] = new("Thermal 80 mm", "حرارتی ۸۰ میلی‌متر"),
            ["PaperA5"] = new("A5 Invoice", "فاکتور A5"),
            ["PaperA4"] = new("A4 Invoice / PDF", "فاکتور A4 / PDF"),
            ["PrintTestInvoice"] = new("Print Test Invoice", "چاپ فاکتور آزمایشی"),
            ["PrintTestDescription"] = new(
                "Open the Windows print dialog with a localized sample invoice.",
                "پنجره چاپ ویندوز را با یک فاکتور نمونه بومی‌سازی‌شده باز کنید."),
            ["PrintDialogOpened"] = new(
                "The system print dialog was opened.",
                "پنجره چاپ سیستم باز شد."),
            ["Printing"] = new("Printing...", "در حال چاپ..."),
            ["PrintFailed"] = new(
                "The invoice was saved, but printing failed.",
                "فاکتور ذخیره شد، اما چاپ انجام نشد."),
            ["PrintFooter"] = new(
                "Thank you for your purchase.",
                "از خرید شما سپاسگزاریم."),
            ["PrintTestProductOne"] = new("Sample Product One", "کالای نمونه یک"),
            ["PrintTestProductTwo"] = new("Sample Product Two", "کالای نمونه دو"),
            ["PrintTestCustomer"] = new("Sample Customer", "مشتری نمونه"),
            ["EndDateValidation"] = new(
                "End date must be the same as or later than start date.",
                "تاریخ پایان نباید قبل از تاریخ شروع باشد.")
        };
    }

    private static IReadOnlyDictionary<string, string>
        BuildTurkishTranslations()
    {
        var translations = Translations.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.En,
            StringComparer.OrdinalIgnoreCase);

        var turkish = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["AppName"] = "Gelişmiş Muhasebe ERP",
            ["OfflineWorkspace"] = "Çevrimdışı finans çalışma alanı",
            ["Dashboard"] = "Panel",
            ["Inventory"] = "Stok Yönetimi",
            ["SalesInvoices"] = "Satış ve Faturalar",
            ["Reports"] = "Raporlar",
            ["BackupSettings"] = "Yedekleme ve Ayarlar",
            ["Workspace"] = "Çalışma Alanı",
            ["LocalDatabase"] = "Yerel veritabanı",
            ["OfflineReady"] = "Çevrimdışı ve hazır",
            ["LocalDate"] = "Yerel tarih",
            ["ToggleTheme"] = "Renk temasını değiştir",
            ["ToggleLanguage"] = "Dili değiştir",
            ["FinancialOverview"] = "Finansal genel bakış",
            ["DashboardSubtitle"] = "Canlı satış, kâr, ödeme ve stok göstergeleri.",
            ["Refresh"] = "Yenile",
            ["Loading"] = "Yükleniyor...",
            ["StartingApplication"] = "Uygulama hazırlanıyor",
            ["StartingApplicationDescription"] =
                "Yerel veritabanı doğrulanıp hazırlanıyor. Bu işlem sırasında pencere yanıt vermeye devam eder.",
            ["StartupRecoveryTitle"] =
                "Veritabanı başlatılamadı",
            ["StartupRecoveryMessage"] =
                "Yerel veritabanı hazırlanamadı. Devam etmeden önce tanılama günlüğünü inceleyin.",
            ["RecoveryMode"] =
                "Uygulama kurtarma modunda.",
            ["DiagnosticLog"] = "Tanılama günlüğü",
            ["DashboardLoadError"] = "Panel verileri yüklenemedi.",
            ["TodaysSales"] = "Bugünkü Satış",
            ["TodaysProfit"] = "Bugünkü Kâr",
            ["TodaysSalesNote"] = "Bugün kaydedilen satışlar",
            ["TodaysProfitNote"] = "Fatura indirimleri sonrası brüt marj",
            ["StockPurchaseValue"] = "Toplam Stok Alış Değeri",
            ["StockPurchaseNote"] = "Stokta tutulan işletme sermayesi",
            ["PotentialGrossProfit"] = "Potansiyel Brüt Kâr",
            ["PotentialGrossProfitNote"] = "Mevcut stoktaki potansiyel kâr",
            ["PaymentBreakdown"] = "Ödeme Dağılımı",
            ["RecordedBalances"] = "İptal edilmemiş kayıtlı fatura bakiyeleri",
            ["Cash"] = "Nakit",
            ["Card"] = "Kart",
            ["Credit"] = "Veresiye",
            ["RevenueSnapshot"] = "Gelir Özeti",
            ["PipelineSummary"] = "Mevcut satış süreci özeti",
            ["TotalRevenue"] = "Toplam Gelir",
            ["PotentialRetailValue"] = "Potansiyel Satış Değeri",
            ["ProductsTracked"] = "Takip Edilen Ürünler",
            ["TopSellingProducts"] = "En Çok Satan Ürünler",
            ["TopSellingSubtitle"] = "İptal edilmemiş faturalardaki satış miktarına göre sıralanır.",
            ["NoSalesProducts"] = "Henüz ürün satışı kaydedilmedi.",
            ["Product"] = "Ürün",
            ["QuantitySold"] = "Satılan Miktar",
            ["NetProfit"] = "Net Kâr",
            ["LowStockAlert"] = "Düşük Stok Uyarısı",
            ["LowStockSubtitle"] = "Beş veya daha az birimi kalan ürünler.",
            ["AllWellStocked"] = "Tüm ürünlerin stoğu yeterli",
            ["NoLowStock"] = "Şu anda uyarı eşiğinde ürün yok.",
            ["SKU"] = "Stok Kodu",
            ["Stock"] = "Stok",
            ["Unit"] = "Birim",
            ["RetailPrice"] = "Satış Fiyatı",
            ["InventoryModule"] = "Stok modülü",
            ["InventoryManagement"] = "Stok Yönetimi",
            ["InventorySubtitle"] = "Ürünleri, fiyatları, birimleri ve depo stoklarını yönetin.",
            ["AddProduct"] = "Ürün Ekle",
            ["SavedSuccessfully"] = "Başarıyla kaydedildi.",
            ["InventoryOperationFailed"] = "Stok işlemi tamamlanamadı.",
            ["SearchProductPlaceholder"] = "Ürün adı, kodu veya barkod ile ara...",
            ["ProductsCount"] = "{0} ürün",
            ["RefreshList"] = "Listeyi yenile",
            ["LoadingInventory"] = "Stok yükleniyor...",
            ["NoProducts"] = "Henüz ürün eklenmedi",
            ["NoSearchResults"] = "Aramayla eşleşen ürün yok",
            ["CreateFirstProduct"] = "Stok takibine başlamak için ilk ürünü oluşturun.",
            ["TryDifferentSearch"] = "Başka bir ürün adı, kodu veya barkod deneyin.",
            ["AddFirstProduct"] = "İlk ürünü ekle",
            ["PurchasePrice"] = "Alış Fiyatı",
            ["Status"] = "Durum",
            ["Actions"] = "İşlemler",
            ["Active"] = "Aktif",
            ["Inactive"] = "Pasif",
            ["Edit"] = "Düzenle",
            ["Delete"] = "Sil",
            ["EditProductTitle"] = "Ürünü düzenle",
            ["DeleteProductTitle"] = "Ürünü sil",
            ["NewInventoryItem"] = "Yeni stok ürünü",
            ["UpdateInventoryItem"] = "Stok ürününü güncelle",
            ["EditProduct"] = "Ürünü Düzenle",
            ["CloseModal"] = "Pencereyi kapat",
            ["ProductName"] = "Ürün Adı",
            ["UnitPlaceholder"] = "Adet, Kg, Metre...",
            ["CurrentStock"] = "Mevcut Stok",
            ["StockEditHelp"] = "Stok miktarı depo bazında yönetilir.",
            ["Description"] = "Açıklama",
            ["ActiveProduct"] = "Aktif ürün",
            ["InactiveHistoryNote"] = "Pasif ürünler geçmiş kayıtlarda korunur.",
            ["Cancel"] = "İptal",
            ["Saving"] = "Kaydediliyor...",
            ["SaveProduct"] = "Ürünü Kaydet",
            ["DeleteProductQuestion"] = "Ürün silinsin mi?",
            ["SoftDeleteDescription"] = "{0} pasif olarak silinecek; geçmiş faturalar korunacaktır.",
            ["Deleting"] = "Siliniyor...",
            ["DeleteProduct"] = "Ürünü Sil",
            ["ProductAdded"] = "{0} stoğa eklendi.",
            ["ProductUpdated"] = "{0} güncellendi.",
            ["ProductRemoved"] = "{0} stok listesinden kaldırıldı.",
            ["PointOfSale"] = "Satış noktası",
            ["CreateSalesInvoice"] = "Satış Faturası Oluştur",
            ["SalesSubtitle"] = "Ürünleri seçin; faturayı ve stok hareketini tek işlemde kaydedin.",
            ["ClearInvoice"] = "Faturayı Temizle",
            ["InvoiceSaved"] = "Fatura başarıyla kaydedildi.",
            ["InvoiceSavedMessage"] = "{0} numaralı fatura kaydedildi ve stok güncellendi.",
            ["InvoiceSaveFailed"] = "Fatura kaydedilemedi.",
            ["AddProducts"] = "Ürün Ekle",
            ["SearchNameSku"] = "Ürün adı, kodu veya barkod ile arayın.",
            ["StartTypingProduct"] = "Ürün adı, kodu veya barkod yazın...",
            ["NoAvailableProduct"] = "Bu aramayla eşleşen stoklu ürün yok.",
            ["ProductOutOfStock"] = "{0} stokta yok.",
            ["Available"] = "mevcut",
            ["InvoiceItems"] = "Fatura Kalemleri",
            ["QuantityLimit"] = "Miktarlar seçili depo stokunu aşamaz.",
            ["LoadingProducts"] = "Ürünler yükleniyor...",
            ["InvoiceEmpty"] = "Fatura boş",
            ["InvoiceEmptyHelp"] = "Fatura oluşturmak için ürün arayın ve seçin.",
            ["AvailableStock"] = "Mevcut",
            ["Quantity"] = "Miktar",
            ["UnitPrice"] = "Birim Fiyat",
            ["LineTotal"] = "Satır Toplamı",
            ["RemoveLine"] = "Satırı kaldır",
            ["Checkout"] = "Tahsilat",
            ["CustomerPaymentDetails"] = "Müşteri ve ödeme bilgileri.",
            ["CustomerName"] = "Müşteri Adı",
            ["CustomerNamePlaceholder"] = "Müşteri adını girin",
            ["PaymentType"] = "Ödeme Türü",
            ["InvoiceStatus"] = "Fatura Durumu",
            ["Settled"] = "Ödendi",
            ["Pending"] = "Bekliyor",
            ["Voided"] = "İptal",
            ["DiscountAmount"] = "Fatura İndirimi",
            ["TaxRate"] = "Vergi / KDV (%)",
            ["TaxAmount"] = "Vergi Tutarı",
            ["ShippingCost"] = "Nakliye Ücreti",
            ["OverheadCost"] = "Dahili Genel Gider",
            ["OverheadHelp"] = "Kâr hesabından düşülür ve müşteriye yansıtılmaz.",
            ["DiscountValidation"] = "İndirim, satır indirimleri sonrası tutarı aşamaz.",
            ["CustomerRequired"] = "Müşteri adı zorunludur.",
            ["AddAtLeastOneProduct"] = "Tahsilattan önce en az bir ürün ekleyin.",
            ["CorrectInvoiceLines"] = "Geçersiz fatura satırlarını düzeltin.",
            ["ValidQuantity"] = "Geçerli bir miktar girin.",
            ["QuantityPositive"] = "Miktar sıfırdan büyük olmalıdır.",
            ["OnlyStockAvailable"] = "Yalnızca {0} {1} mevcut.",
            ["ValidUnitPrice"] = "Geçerli bir birim fiyat girin.",
            ["UnitPriceNonNegative"] = "Birim fiyat negatif olamaz.",
            ["ValidDiscount"] = "Geçerli bir indirim tutarı girin.",
            ["ValidTaxRate"] = "Vergi oranı sıfır ile 100 arasında olmalıdır.",
            ["ValidShippingCost"] = "Negatif olmayan geçerli bir nakliye tutarı girin.",
            ["ValidOverheadCost"] = "Negatif olmayan geçerli bir genel gider girin.",
            ["Subtotal"] = "Ara Toplam",
            ["Discount"] = "İndirim",
            ["Shipping"] = "Nakliye",
            ["FinalAmount"] = "Genel Toplam",
            ["SaveInvoice"] = "Faturayı Kaydet",
            ["SavingInvoice"] = "Fatura Kaydediliyor...",
            ["AtomicInvoiceNote"] = "Fatura, denetim kaydı, kalemler ve stok hareketleri tek veritabanı işleminde kaydedilir.",
            ["FinancialAnalytics"] = "Finansal analiz",
            ["SalesProfitReports"] = "Satış ve Kâr Raporları",
            ["ReportsSubtitle"] = "Geliri, tarihsel kârı, indirimleri ve fatura hareketlerini inceleyin.",
            ["StartDate"] = "Başlangıç Tarihi",
            ["EndDate"] = "Bitiş Tarihi",
            ["ApplyDateRange"] = "Tarih Aralığını Uygula",
            ["ReportLoadError"] = "Rapor yüklenemedi.",
            ["TotalSalesRangeNote"] = "Seçili dönemdeki iptal edilmemiş satışlar",
            ["HistoricalProfitNote"] = "İndirim ve genel gider sonrası tarihsel marj",
            ["TotalDiscounts"] = "Toplam İndirimler",
            ["DiscountsNote"] = "İptal edilmemiş faturalardaki satır ve fatura indirimleri",
            ["InvoicesIssued"] = "Kesilen Faturalar",
            ["TransactionsPeriod"] = "Bu dönemdeki iptal edilmemiş işlem sayısı",
            ["TransactionLedger"] = "Fatura Hareketleri",
            ["InvoicesFromTo"] = "{0} ile {1} arasındaki faturalar.",
            ["LoadingReport"] = "Finansal rapor yükleniyor...",
            ["NoInvoicesRange"] = "Bu tarih aralığında fatura yok",
            ["SelectOtherPeriod"] = "Başka bir dönem seçin veya önce satış faturası oluşturun.",
            ["Invoice"] = "Fatura",
            ["Date"] = "Tarih",
            ["Customer"] = "Müşteri",
            ["Payment"] = "Ödeme",
            ["Items"] = "Kalemler",
            ["Tax"] = "Vergi",
            ["OfflineDataSafety"] = "Çevrimdışı veri güvenliği",
            ["BackupRestore"] = "Yedekleme ve Geri Yükleme",
            ["BackupSubtitle"] = "Tutarlı bir SQLite yedeği alın veya doğrulanmış veritabanını geri yükleyin.",
            ["OperationCompleted"] = "İşlem tamamlandı.",
            ["BackupFailed"] = "Yedekleme işlemi başarısız oldu.",
            ["ExportBackup"] = "Yedeği Dışa Aktar",
            ["ExportBackupDescription"] = "Etkin WAL dosyasını doğrudan kopyalamadan tutarlı veritabanı görüntüsü oluşturur.",
            ["TargetPath"] = "Hedef Yol",
            ["Working"] = "İşleniyor...",
            ["ImportBackup"] = "Yedeği İçe Aktar",
            ["ImportBackupDescription"] = "Bütünlük doğrulamasından sonra etkin yerel veritabanını değiştirir.",
            ["Important"] = "Önemli",
            ["RestoreWarning"] = "Mevcut yerel veriler değiştirilecek. Geri yüklemeden sonra uygulamayı yeniden başlatın.",
            ["RestoreConfirmation"] = "Mevcut veritabanının değiştirileceğini anlıyorum.",
            ["RollbackCopyNote"] = "Geri yükleme sırasında geçici bir geri dönüş kopyası tutulur.",
            ["ChooseBackupRestore"] = "Yedek Seç ve Geri Yükle",
            ["ActiveDatabaseLocation"] = "Etkin Veritabanı Konumu",
            ["DatabaseLocationDescription"] = "Uygulama bu yerel SQLite dosyasını okur ve yazar.",
            ["SelectBackupFile"] = "AdvancedAccounting SQLite yedeğini seçin",
            ["BackupExported"] = "Yedek şuraya aktarıldı: {0}",
            ["BackupRestored"] = "Yedek başarıyla geri yüklendi. Veri girişine devam etmeden uygulamayı yeniden başlatın.",
            ["EndDateValidation"] = "Bitiş tarihi başlangıç tarihinden önce olamaz.",
            ["Warehouse"] = "Depo",
            ["SourceWarehouse"] = "Kaynak Depo",
            ["SelectWarehouse"] = "Depo seçin",
            ["WarehouseRequired"] = "Tahsilattan önce bir kaynak depo seçin.",
            ["PriceTier"] = "Fiyat Kademesi",
            ["RetailTier"] = "Perakende",
            ["WholesaleTier"] = "Toptan",
            ["PartnerTier"] = "Bayi",
            ["WholesalePrice"] = "Toptan Fiyatı",
            ["PartnerPrice"] = "Bayi Fiyatı",
            ["Barcodes"] = "Barkodlar",
            ["BarcodesPlaceholder"] = "Birden çok barkodu virgül veya yeni satırla ayırın.",
            ["InitialWarehouse"] = "Başlangıç Deposu",
            ["InitialStock"] = "Başlangıç Stoğu",
            ["StockManagedPerWarehouse"] = "Stok depo bazında yönetilir. Sonraki düzeltmeler için stok transferi kullanın.",
            ["TotalStock"] = "Toplam Stok",
            ["LineDiscount"] = "Satır İndirimi",
            ["LineTax"] = "Satır Vergisi",
            ["LineDiscountValidation"] = "Satır indirimi brüt satır tutarını aşamaz.",
            ["LineTaxValidation"] = "Satır vergisi negatif olamaz.",
            ["UpcomingCheques"] = "Yaklaşan Vadeli Çekler",
            ["UpcomingChequesSubtitle"] = "Önümüzdeki 30 gün içinde vadesi gelen kayıtlı çekler.",
            ["NoUpcomingCheques"] = "Önümüzdeki 30 gün içinde vadesi gelen kayıtlı çek yok.",
            ["ChequeNumber"] = "Çek Numarası",
            ["BankName"] = "Banka",
            ["Amount"] = "Tutar",
            ["DueDate"] = "Vade Tarihi",
            ["ChequeType"] = "Çek Türü",
            ["Incoming"] = "Alınan",
            ["Outgoing"] = "Verilen",
            ["Registered"] = "Kayıtlı",
            ["Passed"] = "Tahsil Edildi",
            ["Bounced"] = "Karşılıksız",
            ["OperationFailed"] = "İşlem başarısız oldu",
            ["WindowControls"] = "Pencere Kontrolleri",
            ["WindowControlsDescription"] = "Tam ekran satış, büyütülmüş, küçültülmüş ve ortalanmış pencere modları arasında geçiş yapın.",
            ["ToggleFullScreen"] = "Tam Ekranı Değiştir",
            ["MinimizeWindow"] = "Küçült",
            ["MaximizeWindow"] = "Büyüt",
            ["RestoreWindow"] = "Normal Pencere",
            ["CloseWindow"] = "Kapat",
            ["SelectLanguage"] = "Dil seç",
            ["RegionalConfiguration"] = "Bölgesel Yapılandırma",
            ["RegionalConfigurationDescription"] = "Bölge seçimi dil, para birimi, takvim, yön ve yazı tipini birlikte günceller.",
            ["Iran"] = "İran",
            ["Usa"] = "ABD / Uluslararası",
            ["Turkey"] = "Türkiye",
            ["SaudiArabia"] = "Suudi Arabistan",
            ["ActiveRegion"] = "Etkin bölge",
            ["RegionUpdated"] = "Bölgesel ayarlar güncellendi.",
            ["Currency"] = "Para Birimi",
            ["Calendar"] = "Takvim",
            ["Direction"] = "Yön",
            ["Typography"] = "Tipografi",
            ["Rtl"] = "Sağdan sola",
            ["Ltr"] = "Soldan sağa",
            ["Gregorian"] = "Miladi",
            ["Jalali"] = "Hicri Şemsi",
            ["Hijri"] = "Hicri",
            ["RegionChangeFailed"] = "Bölgesel ayarlar güncellenemedi.",
            ["CollapseSidebar"] = "Kenar çubuğunu daralt",
            ["ExpandSidebar"] = "Kenar çubuğunu genişlet",
            ["ThemeGallery"] = "Tema Galerisi",
            ["ThemeGalleryDescription"] = "Pazaryerine hazır bir görsel temayı tüm ERP çalışma alanına uygulayın.",
            ["ActiveTheme"] = "Etkin tema",
            ["ThemeApplied"] = "Tema başarıyla uygulandı.",
            ["ThemeApplyFailed"] = "Tema uygulanamadı.",
            ["ThemeLight"] = "Açık",
            ["ThemeDark"] = "Koyu",
            ["ThemeMidnight"] = "Gece Yarısı",
            ["ThemeEmerald"] = "Zümrüt",
            ["ThemeSunset"] = "Gün Batımı",
            ["FreeTheme"] = "Dahil",
            ["PremiumTheme"] = "Premium",
            ["CommandPalette"] = "Komut Paleti",
            ["CommandPalettePlaceholder"] = "İşlem, ürün, stok kodu veya barkod ara...",
            ["QuickActions"] = "Hızlı İşlemler",
            ["SearchResults"] = "Arama Sonuçları",
            ["NoCommandResults"] = "Eşleşen komut veya ürün yok",
            ["SearchProductsAndActions"] = "Ürün adı, stok kodu, barkod veya sistem işlemi deneyin.",
            ["KeyboardShortcut"] = "paleti aç",
            ["Navigate"] = "gezin",
            ["Open"] = "aç",
            ["OpenDashboard"] = "Paneli Aç",
            ["NewInvoice"] = "Yeni Fatura",
            ["OpenInventory"] = "Stok Yönetimini Aç",
            ["OpenReports"] = "Raporları Aç",
            ["OpenSettings"] = "Ayarları Aç",
            ["WindowActionCompleted"] = "Pencere modu güncellendi.",
            ["PrintInvoice"] = "Satış Faturası",
            ["SaveAndPrint"] = "Kaydet ve Yazdır",
            ["PrintFormat"] = "Yazdırma Biçimi",
            ["Thermal58"] = "58 mm Termal",
            ["Thermal80"] = "80 mm Termal",
            ["PaperA5"] = "A5 Fatura",
            ["PaperA4"] = "A4 Fatura / PDF",
            ["PrintTestInvoice"] = "Test Faturası Yazdır",
            ["PrintTestDescription"] = "Yerelleştirilmiş örnek faturayla Windows yazdırma penceresini açın.",
            ["PrintDialogOpened"] = "Sistem yazdırma penceresi açıldı.",
            ["Printing"] = "Yazdırılıyor...",
            ["PrintFailed"] = "Fatura kaydedildi ancak yazdırma başarısız oldu.",
            ["PrintFooter"] = "Bizi tercih ettiğiniz için teşekkür ederiz.",
            ["PrintTestProductOne"] = "Örnek Ürün Bir",
            ["PrintTestProductTwo"] = "Örnek Ürün İki",
            ["PrintTestCustomer"] = "Örnek Müşteri"
        };

        foreach (var pair in turkish)
        {
            translations[pair.Key] = pair.Value;
        }

        return translations;
    }

    private sealed record Translation(string En, string Fa);
}
