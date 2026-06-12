namespace AdvancedAccounting.Modules.Core.Services;

internal static class RefactoringTranslationCatalog
{
    private static readonly IReadOnlyDictionary<string, Entry> Entries =
        new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase)
        {
            ["MainWarehouse"] = new(
                "Main Warehouse",
                "انبار مرکزی",
                "Ana Depo",
                "المستودع الرئيسي"),
            ["RegionAndCurrency"] = new(
                "Region and currency",
                "منطقه و ارز",
                "Bölge ve para birimi",
                "المنطقة والعملة"),
            ["RegionCurrencyDescription"] = new(
                "Region controls currency and calendar only. Interface language is selected independently.",
                "منطقه فقط ارز و تقویم را کنترل می‌کند. زبان رابط کاربری مستقل انتخاب می‌شود.",
                "Bölge yalnızca para birimini ve takvimi kontrol eder. Arayüz dili bağımsız seçilir.",
                "تتحكم المنطقة في العملة والتقويم فقط. يتم اختيار لغة الواجهة بشكل مستقل."),
            ["SelectRegion"] = new(
                "Select region",
                "انتخاب منطقه",
                "Bölge seç",
                "اختر المنطقة"),
            ["ExchangeRate"] = new(
                "Manual exchange rate",
                "نرخ تبدیل دستی",
                "Manuel döviz kuru",
                "سعر الصرف اليدوي"),
            ["ExchangeRateHelp"] = new(
                "Enter how many base currency units equal one selected currency unit.",
                "تعداد واحد ارز پایه معادل یک واحد ارز انتخابی را وارد کنید.",
                "Bir seçili para biriminin kaç temel para birimine eşit olduğunu girin.",
                "أدخل عدد وحدات العملة الأساسية التي تساوي وحدة واحدة من العملة المحددة."),
            ["OneCurrencyEquals"] = new(
                "1 {0} =",
                "۱ {0} برابر است با",
                "1 {0} =",
                "1 {0} ="),
            ["BaseCurrencyUnit"] = new(
                "base units",
                "واحد ارز پایه",
                "temel birim",
                "وحدة أساسية"),
            ["SaveExchangeRate"] = new(
                "Save exchange rate",
                "ذخیره نرخ تبدیل",
                "Döviz kurunu kaydet",
                "حفظ سعر الصرف"),
            ["ExchangeRateUpdated"] = new(
                "The exchange rate was updated.",
                "نرخ تبدیل به‌روزرسانی شد.",
                "Döviz kuru güncellendi.",
                "تم تحديث سعر الصرف."),
            ["InvalidExchangeRate"] = new(
                "Enter a valid exchange rate greater than zero.",
                "یک نرخ تبدیل معتبر و بزرگ‌تر از صفر وارد کنید.",
                "Sıfırdan büyük geçerli bir döviz kuru girin.",
                "أدخل سعر صرف صالحًا أكبر من الصفر."),
            ["ThemePicker"] = new(
                "Theme",
                "پوسته",
                "Tema",
                "السمة"),
            ["SelectTheme"] = new(
                "Select theme",
                "انتخاب پوسته",
                "Tema seç",
                "اختر السمة"),
            ["AddUser"] = new(
                "Add user",
                "افزودن کاربر",
                "Kullanıcı ekle",
                "إضافة مستخدم"),
            ["UserCreated"] = new(
                "The user account was created.",
                "حساب کاربری ایجاد شد.",
                "Kullanıcı hesabı oluşturuldu.",
                "تم إنشاء حساب المستخدم."),
            ["Role"] = new(
                "Role",
                "نقش",
                "Rol",
                "الدور"),
            ["Administrator"] = new(
                "Administrator",
                "مدیر سیستم",
                "Yönetici",
                "مسؤول النظام"),
            ["StandardUser"] = new(
                "Standard user",
                "کاربر استاندارد",
                "Standart kullanıcı",
                "مستخدم قياسي"),
            ["HireDate"] = new(
                "Hire date",
                "تاریخ شروع همکاری",
                "İşe giriş tarihi",
                "تاريخ التوظيف"),
            ["TotalWorkingHours"] = new(
                "Total working hours",
                "مجموع ساعات کاری",
                "Toplam çalışma saati",
                "إجمالي ساعات العمل"),
            ["UserRoleHelp"] = new(
                "Permissions are enforced by the service layer, not only by the interface.",
                "مجوزها در لایه سرویس اعمال می‌شوند و فقط محدود به رابط کاربری نیستند.",
                "İzinler yalnızca arayüzde değil, hizmet katmanında uygulanır.",
                "يتم فرض الأذونات في طبقة الخدمة وليس في الواجهة فقط."),
            ["Profile"] = new(
                "Profile",
                "پروفایل",
                "Profil",
                "الملف الشخصي"),
            ["Appearance"] = new(
                "Appearance",
                "نمایش",
                "Görünüm",
                "المظهر"),
            ["ExportData"] = new(
                "Export",
                "خروجی",
                "Dışa aktar",
                "تصدير"),
            ["ExportCsv"] = new(
                "CSV",
                "CSV",
                "CSV",
                "CSV"),
            ["ExportExcel"] = new(
                "Excel",
                "Excel",
                "Excel",
                "Excel"),
            ["ExportPdf"] = new(
                "PDF",
                "PDF",
                "PDF",
                "PDF"),
            ["ExportCompleted"] = new(
                "The report export is ready.",
                "خروجی گزارش آماده شد.",
                "Rapor dışa aktarımı hazır.",
                "تصدير التقرير جاهز."),
            ["ImportLicenseFile"] = new(
                "Import license file",
                "ورود فایل لایسنس",
                "Lisans dosyasını içe aktar",
                "استيراد ملف الترخيص"),
            ["LicenseFileHelp"] = new(
                "Choose a UTF-8 text file containing the signed AA1 key.",
                "یک فایل متنی UTF-8 شامل کلید امضاشده AA1 انتخاب کنید.",
                "İmzalı AA1 anahtarını içeren UTF-8 metin dosyasını seçin.",
                "اختر ملف نص UTF-8 يحتوي على مفتاح AA1 الموقع."),
            ["LicenseFileLoaded"] = new(
                "The license key was loaded from the selected file.",
                "کلید لایسنس از فایل انتخاب‌شده بارگذاری شد.",
                "Lisans anahtarı seçilen dosyadan yüklendi.",
                "تم تحميل مفتاح الترخيص من الملف المحدد."),
            ["DatabaseStorageProtected"] = new(
                "Database storage",
                "محل نگهداری پایگاه داده",
                "Veritabanı depolama",
                "تخزين قاعدة البيانات"),
            ["DatabaseStorageProtectedDescription"] = new(
                "Stored in the protected per-user application data directory.",
                "در پوشه محافظت‌شده داده‌های برنامه برای کاربر جاری نگهداری می‌شود.",
                "Kullanıcıya özel korumalı uygulama verisi klasöründe saklanır.",
                "يتم التخزين في مجلد بيانات التطبيق المحمي الخاص بالمستخدم."),
            ["LicenseKeySanitized"] = new(
                "Whitespace and line breaks are removed automatically.",
                "فاصله‌ها و شکست خطوط به‌صورت خودکار حذف می‌شوند.",
                "Boşluklar ve satır sonları otomatik kaldırılır.",
                "تتم إزالة المسافات وفواصل الأسطر تلقائيًا."),
            ["FingerprintLicenseGuidance"] = new(
                "Note: The device fingerprint is only your hardware identifier. Send it to system support to receive a signed activation license key.",
                "توجه: اثر انگشت دستگاه (Fingerprint) صرفاً شناسه سخت‌افزاری شماست. برای دریافت کلید لایسنس فعال‌سازی، باید این شناسه را به پشتیبانی سیستم ارسال کنید.",
                "Not: Cihaz parmak izi yalnızca donanım kimliğinizdir. İmzalı etkinleştirme lisans anahtarını almak için bu kimliği sistem desteğine gönderin.",
                "ملاحظة: بصمة الجهاز هي معرّف الجهاز فقط. أرسلها إلى دعم النظام للحصول على مفتاح ترخيص تفعيل موقّع."),
            ["LicenseFingerprintNotKey"] = new(
                "A device fingerprint was entered instead of a license key. Send the fingerprint to support and paste the signed AA1 key you receive.",
                "شناسه سخت‌افزاری دستگاه به‌جای کلید لایسنس وارد شده است. شناسه را برای پشتیبانی ارسال کنید و کلید امضاشده AA1 دریافتی را وارد نمایید.",
                "Lisans anahtarı yerine cihaz parmak izi girildi. Parmak izini desteğe gönderin ve aldığınız imzalı AA1 anahtarını yapıştırın.",
                "تم إدخال بصمة الجهاز بدل مفتاح الترخيص. أرسل البصمة إلى الدعم ثم أدخل مفتاح AA1 الموقّع الذي تستلمه."),
            ["LicenseKeyStructureInvalid"] = new(
                "The license key structure is invalid. A signed key must use the AA1.payload.signature format.",
                "ساختار کلید لایسنس معتبر نیست. کلید امضاشده باید با قالب AA1.payload.signature وارد شود.",
                "Lisans anahtarı yapısı geçersiz. İmzalı anahtar AA1.payload.signature biçiminde olmalıdır.",
                "بنية مفتاح الترخيص غير صالحة. يجب أن يكون المفتاح الموقّع بصيغة AA1.payload.signature."),
            ["BaseCurrencySelection"] = new(
                "Base currency selection",
                "انتخاب ارز مبنا",
                "Temel para birimi seçimi",
                "اختيار العملة الأساسية"),
            ["BaseCurrencyDescription"] = new(
                "Choose the regional currency used to evaluate base financial values.",
                "ارز منطقه‌ای مورد استفاده برای نمایش و ارزیابی مقادیر مالی پایه را انتخاب کنید.",
                "Temel finansal değerleri değerlendirmek için kullanılacak bölgesel para birimini seçin.",
                "اختر العملة الإقليمية المستخدمة لتقييم القيم المالية الأساسية."),
            ["TargetEvaluation"] = new(
                "Target evaluation and exchange rate",
                "ارزیابی مقصد و نرخ تبدیل",
                "Hedef değerlendirme ve döviz kuru",
                "تقييم العملة المستهدفة وسعر الصرف"),
            ["TargetEvaluationDescription"] = new(
                "Define how many base units equal one unit of the selected currency.",
                "مشخص کنید یک واحد از ارز انتخابی معادل چند واحد پایه است.",
                "Seçilen para biriminin bir biriminin kaç temel birime eşit olduğunu belirleyin.",
                "حدد عدد الوحدات الأساسية التي تساوي وحدة واحدة من العملة المحددة."),
            ["ConversionPreview"] = new(
                "Live conversion preview",
                "پیش‌نمایش زنده تبدیل",
                "Canlı dönüşüm önizlemesi",
                "معاينة التحويل المباشرة"),
            ["DisplayCurrencySelection"] = new(
                "Display currency",
                "ارز نمایشی",
                "Görüntüleme para birimi",
                "عملة العرض"),
            ["DisplayCurrencyDescription"] = new(
                "Choose the currency used to display accounting values. Stored values remain in Toman.",
                "ارزی را انتخاب کنید که مبالغ حسابداری با آن نمایش داده شوند. مقادیر اصلی همچنان به تومان ذخیره می‌شوند.",
                "Muhasebe değerlerinin gösterileceği para birimini seçin. Kayıtlı değerler Tümen olarak kalır.",
                "اختر العملة المستخدمة لعرض القيم المحاسبية. تبقى القيم المخزنة بالتومان."),
            ["ExchangeRateDefinition"] = new(
                "Set the exchange rate",
                "تعیین نرخ تبدیل",
                "Döviz kurunu belirle",
                "تحديد سعر الصرف"),
            ["ExchangeRateDefinitionDescription"] = new(
                "Enter the Toman value of one unit of the selected display currency.",
                "ارزش یک واحد از ارز نمایشی انتخاب‌شده را به تومان وارد کنید.",
                "Seçilen görüntüleme para biriminin bir biriminin Tümen değerini girin.",
                "أدخل قيمة وحدة واحدة من عملة العرض المحددة بالتومان."),
            ["AccountingBaseCurrency"] = new(
                "Accounting base currency",
                "ارز پایه حسابداری",
                "Muhasebe temel para birimi",
                "عملة المحاسبة الأساسية"),
            ["TomanCurrencyName"] = new(
                "Toman",
                "تومان",
                "Tümen",
                "تومان"),
            ["ReadableRate"] = new(
                "Easy-to-read rate",
                "خوانش ساده نرخ",
                "Kolay okunur kur",
                "سعر سهل القراءة"),
            ["ReadableRateValue"] = new(
                "{0} is worth {1}",
                "{0} معادل {1} است",
                "{0}, {1} değerindedir",
                "{0} يساوي {1}"),
            ["DirectConversion"] = new(
                "Direct rate",
                "نرخ مستقیم",
                "Doğrudan kur",
                "السعر المباشر"),
            ["ReverseConversion"] = new(
                "Example conversion",
                "نمونه تبدیل",
                "Örnek dönüşüm",
                "مثال التحويل"),
            ["ExchangeRateExample"] = new(
                "Example: if one {0} equals 200,000 Toman, enter {1}. Thousands separators are added automatically.",
                "مثال: اگر هر {0} معادل ۲۰۰٬۰۰۰ تومان است، عدد {1} را وارد کنید. جداکننده هزارگان خودکار اضافه می‌شود.",
                "Örnek: bir {0} 200.000 Tümen ise {1} girin. Binlik ayırıcılar otomatik eklenir.",
                "مثال: إذا كانت وحدة {0} تساوي ٢٠٠٬٠٠٠ تومان، فأدخل {1}. تضاف فواصل الآلاف تلقائياً."),
            ["BaseCurrencyRateFixed"] = new(
                "Toman is the accounting base currency, so its exchange rate is always fixed at one.",
                "تومان ارز پایه حسابداری است؛ بنابراین نرخ تبدیل آن همیشه برابر یک است.",
                "Tümen muhasebe temel para birimidir; bu nedenle kuru her zaman bire sabittir.",
                "التومان هو عملة المحاسبة الأساسية، لذلك يكون سعره ثابتاً دائماً عند واحد."),
            ["Thousand"] = new(
                "thousand",
                "هزار",
                "bin",
                "ألف"),
            ["Million"] = new(
                "million",
                "میلیون",
                "milyon",
                "مليون"),
            ["Billion"] = new(
                "billion",
                "میلیارد",
                "milyar",
                "مليار"),
            ["LicenseRecoveryEyebrow"] = new(
                "License management",
                "مدیریت مجوز",
                "Lisans yönetimi",
                "إدارة الترخيص"),
            ["LicenseRecovery"] = new(
                "License recovery and renewal",
                "بازیابی و تمدید لایسنس",
                "Lisans kurtarma ve yenileme",
                "استعادة الترخيص وتجديده"),
            ["LicenseRecoverySubtitle"] = new(
                "Use a signed license key only when recovering after a hardware change or renewing this installation.",
                "فقط برای بازیابی پس از تغییر سخت‌افزار یا تمدید این نصب، کلید لایسنس امضاشده را وارد کنید.",
                "İmzalı lisans anahtarını yalnızca donanım değişikliğinden sonra kurtarma veya bu kurulumu yenileme için kullanın.",
                "استخدم مفتاح ترخيص موقّع فقط للاستعادة بعد تغيير الجهاز أو لتجديد هذا التثبيت."),
            ["StoredLicenseDeviceMismatch"] = new(
                "The hardware identifier of this device does not match the license stored in the database. Enter a valid signed license key.",
                "شناسه سخت‌افزاری این دستگاه با مجوز ثبت شده در بانک اطلاعاتی همخوانی ندارد. لطفا کلید لایسنس معتبر وارد کنید.",
                "Bu cihazın donanım kimliği veritabanında kayıtlı lisansla eşleşmiyor. Geçerli imzalı bir lisans anahtarı girin.",
                "معرّف جهاز هذا الجهاز لا يطابق الترخيص المسجل في قاعدة البيانات. أدخل مفتاح ترخيص موقّعاً صالحاً."),
            ["StoredLicenseInvalid"] = new(
                "The stored license state is damaged or invalid. Enter a valid signed license key to recover access.",
                "وضعیت لایسنس ذخیره‌شده معیوب یا نامعتبر است. برای بازیابی دسترسی، کلید لایسنس امضاشده معتبر وارد کنید.",
                "Kayıtlı lisans durumu bozuk veya geçersiz. Erişimi kurtarmak için geçerli imzalı bir lisans anahtarı girin.",
                "حالة الترخيص المخزنة تالفة أو غير صالحة. أدخل مفتاح ترخيص موقّعاً صالحاً لاستعادة الوصول."),
            ["HoursUnit"] = new(
                "Hours",
                "ساعت",
                "Saat",
                "ساعة")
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
