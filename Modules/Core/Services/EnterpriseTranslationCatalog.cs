namespace AdvancedAccounting.Modules.Core.Services;

public static class EnterpriseTranslationCatalog
{
    private static readonly IReadOnlyDictionary<string, Entry> Entries =
        new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase)
        {
            ["PurchaseInvoices"] = new(
                "Purchase Invoices", "فاکتورهای خرید",
                "Satın Alma Faturaları", "فواتير المشتريات"),
            ["Procurement"] = new(
                "Procurement", "تدارکات", "Tedarik", "المشتريات"),
            ["CreatePurchaseInvoice"] = new(
                "Create Purchase Invoice", "ثبت فاکتور خرید",
                "Satın Alma Faturası Oluştur", "إنشاء فاتورة شراء"),
            ["PurchaseInvoiceSubtitle"] = new(
                "Receive products, update warehouse stock, and post accounting entries atomically.",
                "کالا، موجودی انبار و اسناد حسابداری را به‌صورت اتمیک ثبت کنید.",
                "Ürünleri teslim alın, depo stoklarını ve muhasebe kayıtlarını atomik olarak işleyin.",
                "استلم المنتجات وحدّث مخزون المستودع والقيود المحاسبية بشكل ذري."),
            ["PurchaseItems"] = new(
                "Purchase Items", "اقلام خرید",
                "Satın Alma Kalemleri", "بنود الشراء"),
            ["PurchaseItemsSubtitle"] = new(
                "Cost changes produce a live suggested retail price.",
                "با تغییر قیمت خرید، قیمت فروش پیشنهادی زنده محاسبه می‌شود.",
                "Maliyet değişiklikleri canlı önerilen satış fiyatı üretir.",
                "تغييرات التكلفة تولد سعر بيع مقترحاً فورياً."),
            ["DestinationWarehouse"] = new(
                "Destination Warehouse", "انبار مقصد",
                "Hedef Depo", "المستودع الوجهة"),
            ["SelectProduct"] = new(
                "Select a product", "انتخاب کالا",
                "Ürün seçin", "اختر منتجاً"),
            ["DefaultMarkup"] = new(
                "Default Markup (%)", "درصد سود پیش‌فرض",
                "Varsayılan Kâr Oranı (%)", "نسبة الزيادة الافتراضية (%)"),
            ["DefaultMarkupHelp"] = new(
                "Saved locally and applied to new price suggestions.",
                "به‌صورت محلی ذخیره و در پیشنهادهای قیمت جدید اعمال می‌شود.",
                "Yerel olarak kaydedilir ve yeni fiyat önerilerine uygulanır.",
                "تُحفظ محلياً وتُطبق على اقتراحات الأسعار الجديدة."),
            ["UnitCost"] = new(
                "Unit Cost", "بهای واحد", "Birim Maliyet", "تكلفة الوحدة"),
            ["SuggestedRetailPrice"] = new(
                "Suggested Retail Price", "قیمت فروش پیشنهادی",
                "Önerilen Satış Fiyatı", "سعر البيع المقترح"),
            ["UseSuggestedPrice"] = new(
                "Use suggestion", "اعمال پیشنهاد",
                "Öneriyi kullan", "استخدم الاقتراح"),
            ["NoPurchaseItems"] = new(
                "No purchase items yet", "هنوز قلم خریدی اضافه نشده است",
                "Henüz satın alma kalemi yok", "لا توجد بنود شراء بعد"),
            ["AddPurchaseItemsHint"] = new(
                "Select products to begin receiving inventory.",
                "برای شروع ورود موجودی، کالاها را انتخاب کنید.",
                "Stok girişine başlamak için ürün seçin.",
                "اختر المنتجات لبدء استلام المخزون."),
            ["PurchaseSummary"] = new(
                "Purchase Summary", "خلاصه خرید",
                "Satın Alma Özeti", "ملخص الشراء"),
            ["AtomicPurchaseNote"] = new(
                "Invoice, stock, movement ledger, and journal entries commit together.",
                "فاکتور، موجودی، گردش کالا و سند حسابداری هم‌زمان ثبت می‌شوند.",
                "Fatura, stok, hareket defteri ve yevmiye kayıtları birlikte işlenir.",
                "تُحفظ الفاتورة والمخزون وحركة الصنف والقيود معاً."),
            ["SupplierName"] = new(
                "Supplier Name", "نام تأمین‌کننده",
                "Tedarikçi Adı", "اسم المورد"),
            ["SavePurchaseInvoice"] = new(
                "Save Purchase Invoice", "ذخیره فاکتور خرید",
                "Satın Alma Faturasını Kaydet", "حفظ فاتورة الشراء"),
            ["SupplierRequired"] = new(
                "Supplier name is required.", "نام تأمین‌کننده الزامی است.",
                "Tedarikçi adı zorunludur.", "اسم المورد مطلوب."),
            ["PurchaseValidationFailed"] = new(
                "Correct invalid purchase quantities, costs, discounts, taxes, or prices.",
                "مقادیر، هزینه‌ها، تخفیف‌ها، مالیات یا قیمت‌های نامعتبر خرید را اصلاح کنید.",
                "Geçersiz miktar, maliyet, indirim, vergi veya fiyatları düzeltin.",
                "صحح كميات أو تكاليف أو خصومات أو ضرائب أو أسعار الشراء غير الصالحة."),
            ["PurchaseSavedMessage"] = new(
                "Purchase invoice {0} was saved and warehouse stock increased.",
                "فاکتور خرید {0} ذخیره و موجودی انبار افزایش یافت.",
                "{0} satın alma faturası kaydedildi ve depo stoğu artırıldı.",
                "تم حفظ فاتورة الشراء {0} وزيادة مخزون المستودع."),
            ["ValidMarkup"] = new(
                "Enter a valid non-negative markup.", "درصد سود نامنفی معتبر وارد کنید.",
                "Geçerli ve negatif olmayan bir kâr oranı girin.",
                "أدخل نسبة زيادة صالحة وغير سالبة."),
            ["GenerateBarcode"] = new(
                "Generate Unique Barcode", "تولید بارکد یکتا",
                "Benzersiz Barkod Üret", "إنشاء باركود فريد"),
            ["GeneratingBarcode"] = new(
                "Generating...", "در حال تولید...",
                "Üretiliyor...", "جارٍ الإنشاء..."),
            ["ReorderPoint"] = new(
                "Reorder Point", "نقطه سفارش",
                "Yeniden Sipariş Noktası", "نقطة إعادة الطلب"),
            ["ReorderPointHelp"] = new(
                "A low-stock notification is raised at or below this balance.",
                "در موجودی مساوی یا کمتر از این مقدار هشدار صادر می‌شود.",
                "Stok bu seviyeye eşit veya altına indiğinde uyarı oluşturulur.",
                "يصدر تنبيه عند وصول المخزون إلى هذا الرصيد أو أقل."),
            ["ReorderLowStockSubtitle"] = new(
                "Products at or below their warehouse reorder point.",
                "کالاهایی که موجودی آن‌ها به نقطه سفارش انبار رسیده یا کمتر شده است.",
                "Depo yeniden sipariş noktasına ulaşan veya altına inen ürünler.",
                "المنتجات التي بلغ مخزونها نقطة إعادة الطلب أو انخفض عنها."),
            ["CustomerPhone"] = new(
                "Customer Phone", "شماره مشتری",
                "Müşteri Telefonu", "هاتف العميل"),
            ["CustomerPhonePlaceholder"] = new(
                "Optional loyalty identifier", "شناسه اختیاری باشگاه مشتریان",
                "İsteğe bağlı sadakat kimliği", "معرّف ولاء اختياري"),
            ["CustomerClubAutomaticHelp"] = new(
                "Providing a phone number updates loyalty points automatically.",
                "با ثبت شماره، امتیاز باشگاه مشتریان خودکار به‌روزرسانی می‌شود.",
                "Telefon girildiğinde sadakat puanları otomatik güncellenir.",
                "عند إدخال الهاتف تُحدّث نقاط الولاء تلقائياً."),
            ["Search"] = new(
                "Search", "جستجو", "Ara", "بحث"),
            ["ReportSearchPlaceholder"] = new(
                "Invoice, customer, or phone...", "فاکتور، مشتری یا شماره...",
                "Fatura, müşteri veya telefon...", "فاتورة أو عميل أو هاتف..."),
            ["CostingStrategy"] = new(
                "Costing Strategy", "روش بهایابی",
                "Maliyet Yöntemi", "طريقة احتساب التكلفة"),
            ["Fifo"] = new(
                "FIFO", "فایفو", "FIFO", "الوارد أولاً صادر أولاً"),
            ["WeightedAverage"] = new(
                "Weighted Average", "میانگین موزون",
                "Ağırlıklı Ortalama", "المتوسط المرجح"),
            ["CostOfGoodsSold"] = new(
                "Cost of Goods Sold", "بهای تمام‌شده کالای فروش‌رفته",
                "Satılan Malın Maliyeti", "تكلفة البضاعة المباعة"),
            ["GrossProfit"] = new(
                "Gross Profit", "سود ناخالص",
                "Brüt Kâr", "إجمالي الربح"),
            ["OperationalExpenses"] = new(
                "Operational Expenses", "هزینه‌های عملیاتی",
                "Faaliyet Giderleri", "المصروفات التشغيلية"),
            ["NetProfitMargin"] = new(
                "Net Profit Margin", "حاشیه سود خالص",
                "Net Kâr Marjı", "هامش صافي الربح"),
            ["PreviousPage"] = new(
                "Previous", "قبلی", "Önceki", "السابق"),
            ["NextPage"] = new(
                "Next", "بعدی", "Sonraki", "التالي"),
            ["PageOf"] = new(
                "Page {0} of {1}", "صفحه {0} از {1}",
                "Sayfa {0} / {1}", "الصفحة {0} من {1}"),
            ["Notifications"] = new(
                "Notifications", "اعلان‌ها", "Bildirimler", "الإشعارات"),
            ["Dismiss"] = new(
                "Dismiss", "بستن", "Kapat", "إغلاق"),
            ["LowStockNotificationMessage"] = new(
                "{0} in {1}: stock {2}, reorder point {3}.",
                "{0} در {1}: موجودی {2}، نقطه سفارش {3}.",
                "{1} deposunda {0}: stok {2}, sipariş noktası {3}.",
                "{0} في {1}: المخزون {2}، نقطة إعادة الطلب {3}."),
            ["ReminderScheduled"] = new(
                "Next Reminder Scheduled", "یادآور بعدی زمان‌بندی شد",
                "Sonraki Hatırlatıcı Planlandı", "تمت جدولة التذكير التالي"),
            ["ReminderScheduledMessage"] = new(
                "The next occurrence of {0} was created.",
                "تکرار بعدی «{0}» ایجاد شد.",
                "{0} için sonraki tekrar oluşturuldu.",
                "تم إنشاء التكرار التالي لـ {0}.")
        };

    public static bool TryGet(
        string key,
        string languageCode,
        out string value)
    {
        if (!Entries.TryGetValue(key, out var entry))
        {
            value = string.Empty;
            return false;
        }

        value = languageCode switch
        {
            "fa" => entry.Fa,
            "tr" => entry.Tr,
            "ar" => entry.Ar,
            _ => entry.En
        };
        return true;
    }

    private sealed record Entry(
        string En,
        string Fa,
        string Tr,
        string Ar);
}
