namespace AdvancedAccounting.Modules.Core.Services;

internal static class CommercializationTranslationCatalog
{
    private static readonly IReadOnlyDictionary<string, Entry> Entries =
        new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase)
        {
            ["CreateStandardAccount"] = new(
                "Create staff account",
                "ساخت حساب کاربری",
                "Personel hesabı oluştur",
                "إنشاء حساب موظف"),
            ["StandardAccountSubtitle"] = new(
                "Create a standard staff account. Administrative access cannot be requested from this form.",
                "یک حساب استاندارد کارکنان بسازید. از این فرم امکان دریافت دسترسی مدیریتی وجود ندارد.",
                "Standart bir personel hesabı oluşturun. Bu formdan yönetici erişimi talep edilemez.",
                "أنشئ حساب موظف قياسي. لا يمكن طلب صلاحيات المدير من هذا النموذج."),
            ["UsernamePolicy"] = new(
                "Use 3 to 64 letters, numbers, dots, dashes, or underscores.",
                "از ۳ تا ۶۴ حرف، عدد، نقطه، خط تیره یا زیرخط استفاده کنید.",
                "3 ile 64 harf, sayı, nokta, tire veya alt çizgi kullanın.",
                "استخدم من 3 إلى 64 حرفاً أو رقماً أو نقطة أو شرطة أو شرطة سفلية."),
            ["Email"] = new(
                "Email",
                "ایمیل",
                "E-posta",
                "البريد الإلكتروني"),
            ["StandardRoleNotice"] = new(
                "This account is always created with the Salesperson role.",
                "این حساب همیشه با نقش فروشنده و بدون دسترسی مدیریتی ساخته می‌شود.",
                "Bu hesap her zaman Satış Personeli rolüyle oluşturulur.",
                "يُنشأ هذا الحساب دائماً بدور موظف المبيعات دون صلاحيات إدارية."),
            ["CreatingAccount"] = new(
                "Creating account...",
                "در حال ساخت حساب...",
                "Hesap oluşturuluyor...",
                "جارٍ إنشاء الحساب..."),
            ["SignUp"] = new(
                "Sign up",
                "ثبت‌نام",
                "Kayıt ol",
                "إنشاء حساب"),
            ["AlreadyHaveAccount"] = new(
                "Already have an account? Sign in",
                "حساب کاربری دارید؟ وارد شوید",
                "Zaten hesabınız var mı? Oturum açın",
                "لديك حساب بالفعل؟ سجّل الدخول"),
            ["NoAccountSignUp"] = new(
                "Don't have an account? Sign up",
                "حساب کاربری ندارید؟ ثبت‌نام کنید",
                "Hesabınız yok mu? Kayıt olun",
                "ليس لديك حساب؟ أنشئ حساباً"),
            ["AccountCreated"] = new(
                "The account was created successfully.",
                "حساب کاربری با موفقیت ساخته شد.",
                "Hesap başarıyla oluşturuldu.",
                "تم إنشاء الحساب بنجاح."),
            ["AccountCreatedSignInRequired"] = new(
                "The account was created. Return to sign-in and enter your credentials.",
                "حساب ساخته شد. به صفحه ورود برگردید و اطلاعات خود را وارد کنید.",
                "Hesap oluşturuldu. Giriş ekranına dönüp bilgilerinizi girin.",
                "تم إنشاء الحساب. ارجع إلى شاشة الدخول وأدخل بياناتك."),
            ["InvalidFullName"] = new(
                "Enter a valid full name between 2 and 200 characters.",
                "نام و نام خانوادگی معتبر بین ۲ تا ۲۰۰ نویسه وارد کنید.",
                "2 ile 200 karakter arasında geçerli bir ad soyad girin.",
                "أدخل اسماً كاملاً صالحاً من 2 إلى 200 حرف."),
            ["InvalidUsername"] = new(
                "Enter a valid username using the permitted characters.",
                "نام کاربری معتبری با نویسه‌های مجاز وارد کنید.",
                "İzin verilen karakterlerle geçerli bir kullanıcı adı girin.",
                "أدخل اسم مستخدم صالحاً باستخدام المحارف المسموح بها."),
            ["InvalidEmail"] = new(
                "Enter a valid email address.",
                "یک آدرس ایمیل معتبر وارد کنید.",
                "Geçerli bir e-posta adresi girin.",
                "أدخل عنوان بريد إلكتروني صالحاً."),
            ["InvalidPassword"] = new(
                "Password must contain between 8 and 256 characters.",
                "رمز عبور باید بین ۸ تا ۲۵۶ نویسه باشد.",
                "Parola 8 ile 256 karakter arasında olmalıdır.",
                "يجب أن تتكون كلمة المرور من 8 إلى 256 حرفاً."),
            ["EmailExists"] = new(
                "An account with this email already exists.",
                "حسابی با این ایمیل از قبل وجود دارد.",
                "Bu e-posta adresiyle bir hesap zaten var.",
                "يوجد حساب بهذا البريد الإلكتروني بالفعل."),
            ["AccountAlreadyExists"] = new(
                "An account with the supplied username or email already exists.",
                "حسابی با نام کاربری یا ایمیل واردشده از قبل وجود دارد.",
                "Girilen kullanıcı adı veya e-posta ile bir hesap zaten var.",
                "يوجد حساب باسم المستخدم أو البريد الإلكتروني المدخل بالفعل."),
            ["PublicRegistrationUnavailable"] = new(
                "Staff registration is unavailable until the initial manager account is created.",
                "تا زمانی که حساب مدیر اولیه ساخته نشود، ثبت‌نام کارکنان در دسترس نیست.",
                "İlk yönetici hesabı oluşturulana kadar personel kaydı kullanılamaz.",
                "تسجيل الموظفين غير متاح حتى إنشاء حساب المدير الأول."),
            ["RegistrationFailed"] = new(
                "The account could not be created.",
                "ساخت حساب کاربری انجام نشد.",
                "Hesap oluşturulamadı.",
                "تعذر إنشاء الحساب."),
            ["LicenseManagement"] = new(
                "License management",
                "مدیریت لایسنس",
                "Lisans yönetimi",
                "إدارة الترخيص"),
            ["LicenseStatusAndRenewal"] = new(
                "License status and renewal",
                "وضعیت و تمدید لایسنس",
                "Lisans durumu ve yenileme",
                "حالة الترخيص وتجديده"),
            ["LicenseManagementSubtitle"] = new(
                "Review this device license and apply a new signed key without restarting the application.",
                "وضعیت لایسنس این دستگاه را بررسی کنید و کلید امضاشده جدید را بدون راه‌اندازی مجدد اعمال کنید.",
                "Bu cihazın lisansını inceleyin ve uygulamayı yeniden başlatmadan yeni imzalı anahtarı uygulayın.",
                "راجع ترخيص هذا الجهاز وطبّق مفتاحاً موقعاً جديداً دون إعادة تشغيل التطبيق."),
            ["ActiveLicenseTier"] = new(
                "Active tier",
                "سطح فعال",
                "Etkin paket",
                "الفئة النشطة"),
            ["DaysRemaining"] = new(
                "Days remaining",
                "روز باقی‌مانده",
                "Kalan gün",
                "الأيام المتبقية"),
            ["LicenseUnavailable"] = new(
                "Unavailable",
                "در دسترس نیست",
                "Kullanılamıyor",
                "غير متاح"),
            ["NotAvailable"] = new(
                "N/A",
                "نامشخص",
                "Yok",
                "غير متوفر"),
            ["EnterNewLicenseKey"] = new(
                "Enter a new license key",
                "وارد کردن کلید لایسنس جدید",
                "Yeni lisans anahtarı girin",
                "أدخل مفتاح ترخيص جديداً"),
            ["RenewalBackupNotice"] = new(
                "A verified SQLite snapshot is created in AppData/Backups immediately before activation.",
                "بلافاصله پیش از فعال‌سازی، یک Snapshot معتبر SQLite در مسیر AppData/Backups ساخته می‌شود.",
                "Etkinleştirmeden hemen önce AppData/Backups içinde doğrulanmış bir SQLite görüntüsü oluşturulur.",
                "تُنشأ لقطة SQLite موثقة داخل AppData/Backups مباشرة قبل التفعيل."),
            ["ShowLicenseKey"] = new(
                "Show license key",
                "نمایش کلید لایسنس",
                "Lisans anahtarını göster",
                "إظهار مفتاح الترخيص"),
            ["HideLicenseKey"] = new(
                "Hide license key",
                "پنهان کردن کلید لایسنس",
                "Lisans anahtarını gizle",
                "إخفاء مفتاح الترخيص"),
            ["ApplyingLicense"] = new(
                "Backing up and activating...",
                "در حال پشتیبان‌گیری و فعال‌سازی...",
                "Yedekleniyor ve etkinleştiriliyor...",
                "جارٍ النسخ الاحتياطي والتفعيل..."),
            ["ApplyAndActivate"] = new(
                "Apply and activate",
                "اعمال و فعال‌سازی",
                "Uygula ve etkinleştir",
                "تطبيق وتفعيل"),
            ["ManagerRequiredForRenewal"] = new(
                "Only a Sales Manager can replace the active license.",
                "فقط مدیر فروش می‌تواند لایسنس فعال را جایگزین کند.",
                "Etkin lisansı yalnızca Satış Yöneticisi değiştirebilir.",
                "يمكن لمدير المبيعات فقط استبدال الترخيص النشط."),
            ["LicenseValid"] = new(
                "The license key is valid.",
                "کلید لایسنس معتبر است.",
                "Lisans anahtarı geçerli.",
                "مفتاح الترخيص صالح."),
            ["PreRenewalBackupFailed"] = new(
                "The pre-renewal backup failed. The active license was not changed.",
                "پشتیبان‌گیری پیش از تمدید ناموفق بود و لایسنس فعال تغییر نکرد.",
                "Yenileme öncesi yedekleme başarısız oldu. Etkin lisans değiştirilmedi.",
                "فشل النسخ الاحتياطي قبل التجديد ولم يتغير الترخيص النشط."),
            ["LicenseRenewedWithBackup"] = new(
                "The license was activated. Safety backup: {0}",
                "لایسنس فعال شد. نسخه پشتیبان ایمنی: {0}",
                "Lisans etkinleştirildi. Güvenlik yedeği: {0}",
                "تم تفعيل الترخيص. النسخة الاحتياطية الآمنة: {0}"),
            ["LicenseExpiryWarningTitle"] = new(
                "License renewal reminder",
                "یادآوری تمدید لایسنس",
                "Lisans yenileme hatırlatıcısı",
                "تذكير بتجديد الترخيص"),
            ["LicenseExpiryWarningMessage"] = new(
                "Your license expires in {0} days. Please arrange renewal.",
                "اعتبار لایسنس شما تا {0} روز دیگر به اتمام می‌رسد. جهت تمدید اقدام فرمایید.",
                "Lisansınızın süresi {0} gün içinde dolacak. Lütfen yenileme işlemini başlatın.",
                "ستنتهي صلاحية ترخيصك خلال {0} أيام. يرجى البدء بإجراءات التجديد."),
            ["LicenseExpiryCriticalTitle"] = new(
                "License expires very soon",
                "انقضای فوری لایسنس",
                "Lisansın süresi çok yakında doluyor",
                "الترخيص على وشك الانتهاء"),
            ["LicenseExpiryCriticalMessage"] = new(
                "Only {0} days remain. Apply the renewed key now to prevent operational lockout.",
                "فقط {0} روز باقی مانده است. برای جلوگیری از توقف عملیات، کلید تمدیدشده را همین حالا اعمال کنید.",
                "Yalnızca {0} gün kaldı. İşlemlerin kilitlenmesini önlemek için yenilenen anahtarı şimdi uygulayın.",
                "لم يتبق سوى {0} أيام. طبّق المفتاح المجدد الآن لتجنب توقف العمليات."),
            ["RenewLicenseNow"] = new(
                "Renew now",
                "تمدید لایسنس",
                "Şimdi yenile",
                "جدد الآن")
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
