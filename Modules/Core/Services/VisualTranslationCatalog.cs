namespace AdvancedAccounting.Modules.Core.Services;

internal static class VisualTranslationCatalog
{
    private static readonly IReadOnlyDictionary<string, TranslationSet>
        Translations = new Dictionary<string, TranslationSet>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["DashboardTrends"] = new(
                "Interactive analytics",
                "تحلیل‌های تعاملی",
                "Etkileşimli analizler",
                "التحليلات التفاعلية"),
            ["RevenueTrend"] = new(
                "Revenue trend",
                "روند فروش",
                "Gelir eğilimi",
                "اتجاه الإيرادات"),
            ["RevenueTrendSubtitle"] = new(
                "Daily non-voided revenue during the last 14 days.",
                "فروش روزانه فاکتورهای ابطال‌نشده در ۱۴ روز اخیر.",
                "Son 14 gündeki iptal edilmemiş günlük gelir.",
                "الإيرادات اليومية غير الملغاة خلال آخر 14 يوماً."),
            ["PaymentMixChart"] = new(
                "Payment mix",
                "ترکیب روش‌های پرداخت",
                "Ödeme dağılımı",
                "مزيج طرق الدفع"),
            ["PaymentMixChartSubtitle"] = new(
                "Recorded cash, card, and credit balances.",
                "مانده ثبت‌شده پرداخت‌های نقدی، کارت و اعتباری.",
                "Kayıtlı nakit, kart ve veresiye bakiyeleri.",
                "أرصدة النقد والبطاقات والائتمان المسجلة."),
            ["StockDistributionChart"] = new(
                "Stock distribution",
                "توزیع موجودی انبار",
                "Stok dağılımı",
                "توزيع المخزون"),
            ["StockDistributionSubtitle"] = new(
                "Current stock concentration across leading products.",
                "تمرکز موجودی فعلی میان کالاهای اصلی.",
                "Önde gelen ürünlerdeki mevcut stok yoğunluğu.",
                "تركيز المخزون الحالي بين المنتجات الرئيسية."),
            ["NoChartData"] = new(
                "No chart data yet",
                "هنوز داده‌ای برای نمودار وجود ندارد",
                "Henüz grafik verisi yok",
                "لا توجد بيانات للرسم بعد"),
            ["NoChartDataHint"] = new(
                "Transactions and stock movements will appear here automatically.",
                "تراکنش‌ها و گردش موجودی به‌صورت خودکار اینجا نمایش داده می‌شوند.",
                "İşlemler ve stok hareketleri burada otomatik olarak görünecek.",
                "ستظهر المعاملات وحركات المخزون هنا تلقائياً."),
            ["NoInvoicesToday"] = new(
                "No invoices issued today",
                "امروز فاکتوری صادر نشده است",
                "Bugün fatura düzenlenmedi",
                "لم تصدر فواتير اليوم"),
            ["StartFirstSale"] = new(
                "Start your first sale to populate the financial dashboard.",
                "اولین فروش را ثبت کنید تا داشبورد مالی تکمیل شود.",
                "Finans panelini doldurmak için ilk satışınızı başlatın.",
                "ابدأ أول عملية بيع لملء لوحة المعلومات المالية."),
            ["LoadingFinancialData"] = new(
                "Loading financial analytics",
                "در حال بارگذاری تحلیل‌های مالی",
                "Finansal analizler yükleniyor",
                "جارٍ تحميل التحليلات المالية"),
            ["NoTopProducts"] = new(
                "No best-selling products yet",
                "هنوز کالای پرفروشی ثبت نشده است",
                "Henüz çok satan ürün yok",
                "لا توجد منتجات مبيعة بعد"),
            ["BuildSalesHistory"] = new(
                "Issued invoices will build this ranking automatically.",
                "فاکتورهای صادرشده این رتبه‌بندی را به‌صورت خودکار می‌سازند.",
                "Düzenlenen faturalar bu sıralamayı otomatik oluşturur.",
                "ستنشئ الفواتير الصادرة هذا الترتيب تلقائياً."),
            ["ChartValue"] = new(
                "Value",
                "مقدار",
                "Değer",
                "القيمة"),
            ["LastFourteenDays"] = new(
                "Last 14 days",
                "۱۴ روز اخیر",
                "Son 14 gün",
                "آخر 14 يوماً"),
            ["InvalidLocalizedDate"] = new(
                "Enter a valid date.",
                "یک تاریخ معتبر وارد کنید.",
                "Geçerli bir tarih girin.",
                "أدخل تاريخاً صالحاً."),
            ["JalaliDateInputHint"] = new(
                "Enter the Solar Hijri date as yyyy/MM/dd.",
                "تاریخ شمسی را به‌صورت سال/ماه/روز وارد کنید.",
                "Hicri Şemsi tarihi yyyy/AA/gg biçiminde girin.",
                "أدخل التاريخ الهجري الشمسي بصيغة سنة/شهر/يوم."),
            ["WindowDragRegion"] = new(
                "Drag application window",
                "جابجایی پنجره برنامه",
                "Uygulama penceresini taşı",
                "سحب نافذة التطبيق"),
            ["Language"] = new(
                "Language",
                "زبان",
                "Dil",
                "اللغة"),
            ["SwitchToLanguage"] = new(
                "Switch to {0}",
                "تغییر زبان به {0}",
                "{0} diline geç",
                "التبديل إلى {0}")
        };

    public static bool TryGet(
        string key,
        string language,
        out string value)
    {
        if (!Translations.TryGetValue(key, out var translation))
        {
            value = string.Empty;
            return false;
        }

        value = language.ToLowerInvariant() switch
        {
            "fa" => translation.Fa,
            "tr" => translation.Tr,
            "ar" => translation.Ar,
            _ => translation.En
        };

        return true;
    }

    private sealed record TranslationSet(
        string En,
        string Fa,
        string Tr,
        string Ar);
}
