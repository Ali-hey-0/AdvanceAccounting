namespace AdvancedAccounting.Modules.Core.Services;

internal static class ProductionTranslationCatalog
{
    private static readonly IReadOnlyDictionary<string, Entry> Entries =
        new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase)
        {
            ["LicenseActivation"] = new(
                "License activation",
                "فعال‌سازی مجوز",
                "Lisans etkinleştirme",
                "تفعيل الترخيص"),
            ["LicenseActivationSubtitle"] = new(
                "Activate this device with a signed offline license key.",
                "این دستگاه را با کلید مجوز آفلاین امضاشده فعال کنید.",
                "Bu cihazı imzalı çevrimdışı lisans anahtarıyla etkinleştirin.",
                "فعّل هذا الجهاز بمفتاح ترخيص غير متصل وموقّع."),
            ["DeviceFingerprint"] = new(
                "Device fingerprint",
                "شناسه سخت‌افزاری دستگاه",
                "Cihaz parmak izi",
                "بصمة الجهاز"),
            ["CopyFingerprint"] = new(
                "Copy fingerprint",
                "کپی شناسه",
                "Parmak izini kopyala",
                "نسخ البصمة"),
            ["FingerprintCopied"] = new(
                "The device fingerprint was copied.",
                "شناسه دستگاه کپی شد.",
                "Cihaz parmak izi kopyalandı.",
                "تم نسخ بصمة الجهاز."),
            ["LicenseKey"] = new(
                "License key",
                "کلید مجوز",
                "Lisans anahtarı",
                "مفتاح الترخيص"),
            ["LicenseKeyPlaceholder"] = new(
                "Paste the signed AA1 license key",
                "کلید امضاشده AA1 را وارد کنید",
                "İmzalı AA1 lisans anahtarını yapıştırın",
                "ألصق مفتاح ترخيص AA1 الموقّع"),
            ["LicenseKeyRequired"] = new(
                "Enter a license key.",
                "کلید مجوز را وارد کنید.",
                "Bir lisans anahtarı girin.",
                "أدخل مفتاح الترخيص."),
            ["ActivateLicense"] = new(
                "Activate license",
                "فعال‌سازی مجوز",
                "Lisansı etkinleştir",
                "تفعيل الترخيص"),
            ["ActivatingLicense"] = new(
                "Validating license...",
                "در حال اعتبارسنجی مجوز...",
                "Lisans doğrulanıyor...",
                "جارٍ التحقق من الترخيص..."),
            ["LicenseActivated"] = new(
                "The license was activated successfully.",
                "مجوز با موفقیت فعال شد.",
                "Lisans başarıyla etkinleştirildi.",
                "تم تفعيل الترخيص بنجاح."),
            ["LicenseInvalid"] = new(
                "The license signature or payload is invalid.",
                "امضا یا اطلاعات کلید مجوز معتبر نیست.",
                "Lisans imzası veya içeriği geçersiz.",
                "توقيع الترخيص أو بياناته غير صالحة."),
            ["LicenseExpired"] = new(
                "This license has expired.",
                "اعتبار این مجوز پایان یافته است.",
                "Bu lisansın süresi dolmuş.",
                "انتهت صلاحية هذا الترخيص."),
            ["LicenseDeviceMismatch"] = new(
                "This license belongs to another device.",
                "این مجوز برای دستگاه دیگری صادر شده است.",
                "Bu lisans başka bir cihaza aittir.",
                "هذا الترخيص مخصص لجهاز آخر."),
            ["LicenseType"] = new(
                "License type",
                "نوع مجوز",
                "Lisans türü",
                "نوع الترخيص"),
            ["LicenseExpires"] = new(
                "Expires",
                "تاریخ انقضا",
                "Bitiş tarihi",
                "تاريخ الانتهاء"),
            ["LicenseFree"] = new(
                "Free",
                "رایگان",
                "Ücretsiz",
                "مجاني"),
            ["LicensePremium"] = new(
                "Premium",
                "ویژه",
                "Premium",
                "مميز"),
            ["PremiumLicenseRequired"] = new(
                "A Premium license is required for this feature.",
                "برای این قابلیت به مجوز ویژه نیاز است.",
                "Bu özellik için Premium lisans gereklidir.",
                "تتطلب هذه الميزة ترخيصاً مميزاً."),
            ["InitialAdministrator"] = new(
                "Create system administrator",
                "ساخت مدیر سیستم",
                "Sistem yöneticisi oluştur",
                "إنشاء مسؤول النظام"),
            ["InitialAdministratorSubtitle"] = new(
                "Create the first local Sales Manager account to secure this installation.",
                "برای ایمن‌سازی این نصب، اولین حساب مدیر فروش محلی را ایجاد کنید.",
                "Bu kurulumu güvenceye almak için ilk yerel Satış Yöneticisi hesabını oluşturun.",
                "أنشئ أول حساب محلي لمدير المبيعات لتأمين هذا التثبيت."),
            ["ConfirmPassword"] = new(
                "Confirm password",
                "تکرار رمز عبور",
                "Parolayı doğrula",
                "تأكيد كلمة المرور"),
            ["PasswordsDoNotMatch"] = new(
                "The password confirmation does not match.",
                "تکرار رمز عبور مطابقت ندارد.",
                "Parola doğrulaması eşleşmiyor.",
                "تأكيد كلمة المرور غير متطابق."),
            ["CreatingAdministrator"] = new(
                "Creating administrator...",
                "در حال ساخت مدیر...",
                "Yönetici oluşturuluyor...",
                "جارٍ إنشاء المسؤول..."),
            ["InventoryAdvancedFilters"] = new(
                "Advanced inventory filters",
                "فیلترهای پیشرفته انبار",
                "Gelişmiş stok filtreleri",
                "مرشحات المخزون المتقدمة"),
            ["InventoryAdvancedFiltersHint"] = new(
                "Filter by identity, date, stock balance, and operational status.",
                "بر اساس مشخصات کالا، تاریخ، موجودی و وضعیت عملیاتی فیلتر کنید.",
                "Kimlik, tarih, stok bakiyesi ve çalışma durumuna göre filtreleyin.",
                "رشّح حسب بيانات المنتج والتاريخ والرصيد والحالة التشغيلية."),
            ["DateField"] = new(
                "Date field",
                "نوع تاریخ",
                "Tarih alanı",
                "حقل التاريخ"),
            ["CreatedDate"] = new(
                "Created date",
                "تاریخ ایجاد",
                "Oluşturulma tarihi",
                "تاريخ الإنشاء"),
            ["ModifiedDate"] = new(
                "Modified date",
                "تاریخ ویرایش",
                "Değiştirilme tarihi",
                "تاريخ التعديل"),
            ["UseDateRange"] = new(
                "Enable date range",
                "فعال‌سازی بازه تاریخ",
                "Tarih aralığını etkinleştir",
                "تفعيل نطاق التاريخ"),
            ["MinimumStock"] = new(
                "Minimum stock",
                "حداقل موجودی",
                "Minimum stok",
                "الحد الأدنى للمخزون"),
            ["MaximumStock"] = new(
                "Maximum stock",
                "حداکثر موجودی",
                "Maksimum stok",
                "الحد الأقصى للمخزون"),
            ["OperationalStatus"] = new(
                "Operational status",
                "وضعیت عملیاتی",
                "Çalışma durumu",
                "الحالة التشغيلية"),
            ["AllStatuses"] = new(
                "All statuses",
                "همه وضعیت‌ها",
                "Tüm durumlar",
                "كل الحالات"),
            ["ApplyFilters"] = new(
                "Apply filters",
                "اعمال فیلترها",
                "Filtreleri uygula",
                "تطبيق المرشحات"),
            ["ClearFilters"] = new(
                "Clear filters",
                "پاک‌کردن فیلترها",
                "Filtreleri temizle",
                "مسح المرشحات"),
            ["InvalidStockRange"] = new(
                "Minimum stock cannot be greater than maximum stock.",
                "حداقل موجودی نمی‌تواند از حداکثر موجودی بیشتر باشد.",
                "Minimum stok, maksimum stoktan büyük olamaz.",
                "لا يمكن أن يكون الحد الأدنى للمخزون أكبر من الحد الأقصى."),
            ["InvalidDateRange"] = new(
                "Start date cannot be after end date.",
                "تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد.",
                "Başlangıç tarihi bitiş tarihinden sonra olamaz.",
                "لا يمكن أن يكون تاريخ البداية بعد تاريخ النهاية.")
        };

    public static bool TryGet(
        string key,
        string language,
        out string value)
    {
        if (!Entries.TryGetValue(key, out var entry))
        {
            value = string.Empty;
            return false;
        }

        value = language.ToLowerInvariant() switch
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
