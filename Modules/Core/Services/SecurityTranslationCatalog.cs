namespace AdvancedAccounting.Modules.Core.Services;

public static class SecurityTranslationCatalog
{
    private static readonly IReadOnlyDictionary<string, Entry> Entries =
        new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase)
        {
            ["StartupRecoveryTitle"] = new(
                "Database recovery mode",
                "حالت بازیابی پایگاه داده",
                "Veritabanı kurtarma modu",
                "وضع استرداد قاعدة البيانات"),
            ["StartupRecoveryMessage"] = new(
                "The database could not be initialized. The application remains open in read-only recovery mode. Review the diagnostic log and apply the pending reviewed migration.",
                "پایگاه داده راه‌اندازی نشد. برنامه در حالت بازیابی فقط‌خواندنی باز مانده است. گزارش خطا را بررسی و migration تأییدشده معوق را اعمال کنید.",
                "Veritabanı başlatılamadı. Uygulama salt okunur kurtarma modunda açık kaldı. Tanılama günlüğünü inceleyin ve bekleyen onaylı geçişi uygulayın.",
                "تعذر تهيئة قاعدة البيانات. بقي التطبيق مفتوحاً في وضع الاسترداد للقراءة فقط. راجع سجل التشخيص وطبّق الترحيل المعتمد المعلّق."),
            ["DiagnosticLog"] = new(
                "Diagnostic log",
                "گزارش خطا",
                "Tanılama günlüğü",
                "سجل التشخيص"),
            ["Close"] = new("Close", "بستن", "Kapat", "إغلاق"),
            ["SignIn"] = new(
                "Sign in",
                "ورود",
                "Oturum aç",
                "تسجيل الدخول"),
            ["SecureWorkspace"] = new(
                "Secure ERP workspace",
                "فضای امن سامانه",
                "Güvenli ERP çalışma alanı",
                "مساحة عمل ERP آمنة"),
            ["LoginSubtitle"] = new(
                "Sign in to start an attendance session.",
                "برای شروع جلسه حضور و غیاب وارد شوید.",
                "Devam kaydını başlatmak için oturum açın.",
                "سجّل الدخول لبدء جلسة الحضور."),
            ["Username"] = new(
                "Username",
                "نام کاربری",
                "Kullanıcı adı",
                "اسم المستخدم"),
            ["Password"] = new(
                "Password",
                "رمز عبور",
                "Parola",
                "كلمة المرور"),
            ["FullName"] = new(
                "Full name",
                "نام و نام خانوادگی",
                "Ad soyad",
                "الاسم الكامل"),
            ["InvalidCredentials"] = new(
                "The username or password is incorrect, or the account is inactive.",
                "نام کاربری یا رمز عبور نادرست است، یا حساب غیرفعال شده است.",
                "Kullanıcı adı veya parola yanlış ya da hesap pasif.",
                "اسم المستخدم أو كلمة المرور غير صحيحة، أو الحساب غير نشط."),
            ["FirstManagerSetup"] = new(
                "Create the first manager",
                "ساخت مدیر اولیه",
                "İlk yöneticiyi oluştur",
                "إنشاء المدير الأول"),
            ["FirstManagerHelp"] = new(
                "No user exists. This one-time form creates the Sales Manager account.",
                "هنوز کاربری وجود ندارد. این فرم یک‌بار حساب مدیر فروش را ایجاد می‌کند.",
                "Henüz kullanıcı yok. Bu tek seferlik form Satış Yöneticisi hesabını oluşturur.",
                "لا يوجد مستخدم بعد. ينشئ هذا النموذج لمرة واحدة حساب مدير المبيعات."),
            ["CreateManager"] = new(
                "Create manager and sign in",
                "ساخت مدیر و ورود",
                "Yöneticiyi oluştur ve giriş yap",
                "إنشاء المدير وتسجيل الدخول"),
            ["PasswordPolicy"] = new(
                "Use at least 8 characters.",
                "حداقل ۸ نویسه وارد کنید.",
                "En az 8 karakter kullanın.",
                "استخدم 8 أحرف على الأقل."),
            ["UserManagement"] = new(
                "User management",
                "مدیریت کاربران",
                "Kullanıcı yönetimi",
                "إدارة المستخدمين"),
            ["StaffSecurity"] = new(
                "Staff security and performance",
                "امنیت و عملکرد کارکنان",
                "Personel güvenliği ve performansı",
                "أمن الموظفين وأداؤهم"),
            ["UserManagementSubtitle"] = new(
                "Create salesperson accounts, review sales, and audit attendance.",
                "حساب فروشندگان را بسازید، فروش و حضور آن‌ها را بررسی کنید.",
                "Satış personeli hesapları oluşturun, satışları ve devam durumunu inceleyin.",
                "أنشئ حسابات البائعين وراجع المبيعات والحضور."),
            ["AddSalesperson"] = new(
                "Add salesperson",
                "افزودن فروشنده",
                "Satış personeli ekle",
                "إضافة بائع"),
            ["ActiveStaff"] = new(
                "Active staff",
                "کارکنان فعال",
                "Aktif personel",
                "الموظفون النشطون"),
            ["TotalSales"] = new(
                "Total sales",
                "فروش کل",
                "Toplam satış",
                "إجمالي المبيعات"),
            ["Terminate"] = new(
                "Deactivate",
                "غیرفعال‌سازی",
                "Devre dışı bırak",
                "إلغاء التنشيط"),
            ["AccountInactive"] = new(
                "Inactive",
                "غیرفعال",
                "Pasif",
                "غير نشط"),
            ["SalespersonCreated"] = new(
                "The salesperson account was created.",
                "حساب فروشنده ساخته شد.",
                "Satış personeli hesabı oluşturuldu.",
                "تم إنشاء حساب البائع."),
            ["UsernameExists"] = new(
                "This username already exists.",
                "این نام کاربری قبلاً ثبت شده است.",
                "Bu kullanıcı adı zaten mevcut.",
                "اسم المستخدم موجود بالفعل."),
            ["AccountTerminated"] = new(
                "The salesperson account was deactivated.",
                "حساب فروشنده غیرفعال شد.",
                "Satış personeli hesabı devre dışı bırakıldı.",
                "تم إلغاء تنشيط حساب البائع."),
            ["AttendanceOverview"] = new(
                "Attendance overview",
                "نمای کلی حضور و غیاب",
                "Devam durumu özeti",
                "نظرة عامة على الحضور"),
            ["AttendanceSubtitle"] = new(
                "Clock-in, clock-out, and calculated daily working hours.",
                "زمان ورود، خروج و ساعت کاری محاسبه‌شده روزانه.",
                "Giriş, çıkış ve hesaplanan günlük çalışma saatleri.",
                "وقت الدخول والخروج وساعات العمل اليومية المحسوبة."),
            ["LoginTime"] = new(
                "Clock in",
                "زمان ورود",
                "Giriş",
                "وقت الدخول"),
            ["LogoutTime"] = new(
                "Clock out",
                "زمان خروج",
                "Çıkış",
                "وقت الخروج"),
            ["WorkingHours"] = new(
                "Working hours",
                "ساعت کاری",
                "Çalışma saati",
                "ساعات العمل"),
            ["OpenSession"] = new(
                "Active session",
                "جلسه فعال",
                "Aktif oturum",
                "جلسة نشطة"),
            ["SelectStaffMember"] = new(
                "Select a staff member to view attendance.",
                "برای مشاهده حضور و غیاب یک کارمند را انتخاب کنید.",
                "Devam durumunu görmek için bir personel seçin.",
                "اختر موظفاً لعرض الحضور."),
            ["NoAttendanceRecords"] = new(
                "No attendance records exist for this range.",
                "در این بازه سابقه حضوری وجود ندارد.",
                "Bu aralıkta devam kaydı yok.",
                "لا توجد سجلات حضور لهذه الفترة."),
            ["ManagerOnly"] = new(
                "Manager access only",
                "فقط دسترسی مدیر",
                "Yalnızca yönetici erişimi",
                "للمدير فقط"),
            ["AccessDenied"] = new(
                "You do not have permission to open this section.",
                "شما مجوز دسترسی به این بخش را ندارید.",
                "Bu bölümü açma izniniz yok.",
                "ليس لديك إذن لفتح هذا القسم."),
            ["CurrentUser"] = new(
                "Current user",
                "کاربر جاری",
                "Geçerli kullanıcı",
                "المستخدم الحالي"),
            ["Logout"] = new(
                "Sign out",
                "خروج",
                "Oturumu kapat",
                "تسجيل الخروج"),
            ["SalesManager"] = new(
                "Sales Manager",
                "مدیر فروش",
                "Satış Yöneticisi",
                "مدير المبيعات"),
            ["Salesperson"] = new(
                "Salesperson",
                "فروشنده",
                "Satış Personeli",
                "البائع"),
            ["LoadingStaff"] = new(
                "Loading staff data...",
                "در حال بارگذاری اطلاعات کارکنان...",
                "Personel verileri yükleniyor...",
                "جار تحميل بيانات الموظفين..."),
            ["RecoveryMode"] = new(
                "Database recovery mode is active. Data operations are disabled until the schema is repaired.",
                "حالت بازیابی پایگاه داده فعال است. تا اصلاح schema عملیات داده غیرفعال است.",
                "Veritabanı kurtarma modu etkin. Şema onarılana kadar veri işlemleri devre dışıdır.",
                "وضع استرداد قاعدة البيانات نشط. عمليات البيانات معطلة حتى إصلاح المخطط.")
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
