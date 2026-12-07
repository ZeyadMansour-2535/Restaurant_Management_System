using System.Globalization;

namespace RestaurantManagementSystem.Helpers;

public static class UiLanguage
{
    private static readonly IReadOnlyDictionary<string, string> Arabic = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["RESTAURANT POS"] = "نظام نقاط بيع المطعم",
        ["Restaurant Management System"] = "نظام إدارة المطعم",
        ["RESTAURANT\nMANAGEMENT"] = "إدارة\nالمطعم",
        ["Dashboard"] = "لوحة التحكم",
        ["Recent orders"] = "الطلبات الأخيرة",
        ["Orders today"] = "طلبات اليوم",
        ["Sales today"] = "مبيعات اليوم",
        ["Pending orders"] = "طلبات معلّقة",
        ["Available tables"] = "طاولات متاحة",
        ["Occupied tables"] = "طاولات مشغولة",
        ["Refresh"] = "تحديث",
        ["Refresh orders"] = "تحديث الطلبات",
        ["Log out"] = "تسجيل الخروج",
        ["Orders"] = "الطلبات",
        ["Menu items"] = "أصناف القائمة",
        ["ID"] = "المعرّف",
        ["Name"] = "الاسم",
        ["Item"] = "الصنف",
        ["Order"] = "الطلب",
        ["Date"] = "التاريخ",
        ["Type"] = "النوع",
        ["Status"] = "الحالة",
        ["Total"] = "الإجمالي",
        ["Pending"] = "معلّق",
        ["Completed"] = "مكتمل",
        ["Cancelled"] = "ملغي",
        ["Occupied"] = "مشغولة",
        ["Unavailable"] = "غير متاح",
        ["Add item"] = "إضافة صنف",
        ["Remove selected"] = "إزالة المحدد",
        ["Tables"] = "الطاولات",
        ["Customers"] = "العملاء",
        ["Orders and Billing"] = "الطلبات والفواتير",
        ["Menu Management"] = "إدارة القائمة",
        ["Table Management"] = "إدارة الطاولات",
        ["Customer Management"] = "إدارة العملاء",
        ["Search item name"] = "ابحث عن صنف",
        ["Search menu"] = "ابحث في القائمة",
        ["Search table number or status"] = "ابحث برقم الطاولة أو حالتها",
        ["Search customer name or phone"] = "ابحث باسم العميل أو هاتفه",
        ["All categories"] = "كل الفئات",
        ["Item name"] = "اسم الصنف",
        ["Category"] = "الفئة",
        ["Price"] = "السعر",
        ["Available"] = "متاح",
        ["Add"] = "إضافة",
        ["Save changes"] = "حفظ التعديلات",
        ["Delete"] = "حذف",
        ["Clear"] = "مسح",
        ["Table number"] = "رقم الطاولة",
        ["Renumber selected"] = "تغيير رقم المحددة",
        ["Delete selected"] = "حذف المحددة",
        ["Customer name"] = "اسم العميل",
        ["Phone (optional)"] = "الهاتف (اختياري)",
        ["Order history"] = "سجل الطلبات",
        ["Order type"] = "نوع الطلب",
        ["Customer"] = "العميل",
        ["Table"] = "الطاولة",
        ["Dine-In"] = "تناول في المطعم",
        ["Takeaway"] = "سفري",
        ["Walk-in customer"] = "عميل مباشر",
        ["Add selected menu item"] = "إضافة الصنف المحدد",
        ["Remove item"] = "إزالة الصنف",
        ["Save order"] = "حفظ الطلب",
        ["Complete"] = "إتمام",
        ["Cancel"] = "إلغاء",
        ["Edit pending"] = "تعديل المعلّق",
        ["View receipt"] = "عرض الإيصال",
        ["Print receipt"] = "طباعة الإيصال",
        ["Unit price"] = "سعر الوحدة",
        ["Line total"] = "إجمالي السطر",
        ["Qty"] = "الكمية",
        ["Username"] = "اسم المستخدم",
        ["Password"] = "كلمة المرور",
        ["Confirm password (first setup only)"] = "تأكيد كلمة المرور (للإعداد الأول فقط)",
        ["Show password"] = "إظهار كلمة المرور",
        ["Sign in"] = "تسجيل الدخول",
        ["Create first administrator"] = "إنشاء أول مدير",
        ["Sign in to continue"] = "سجّل الدخول للمتابعة",
        ["Database connected."] = "تم الاتصال بقاعدة البيانات.",
        ["Unable to connect to the configured database."] = "تعذّر الاتصال بقاعدة البيانات المحددة.",
        ["No users exist. Create an administrator with a 12+ character password."] = "لا توجد حسابات. أنشئ مديرًا بكلمة مرور من 12 حرفًا على الأقل.",
        ["Administrator created. Signing in…"] = "تم إنشاء المدير. جارٍ تسجيل الدخول…"
    };

    public static bool IsArabic { get; private set; }

    public static void Toggle()
    {
        IsArabic = !IsArabic;
    }

    public static void Apply(Form form)
    {
        form.RightToLeft = IsArabic ? RightToLeft.Yes : RightToLeft.No;
        form.RightToLeftLayout = IsArabic;
        form.Text = Translate(form.Text);
        ApplyControls(form.Controls);
    }

    public static string FormatCurrentDate(DateTime value) =>
        value.ToString("dddd, dd MMMM yyyy", IsArabic
            ? CultureInfo.GetCultureInfo("ar")
            : CultureInfo.CurrentCulture);

    public static string FormatGridValue(string value) => Translate(value);

    private static void ApplyControls(Control.ControlCollection controls)
    {
        foreach (Control control in controls)
        {
            control.Text = Translate(control.Text);
            if (control is Label label)
            {
                label.TextAlign = LocalizeAlignment(label.TextAlign);
            }
            else if (control is ButtonBase button)
            {
                button.TextAlign = LocalizeAlignment(button.TextAlign);
            }

            if (control is TextBox textBox)
            {
                textBox.PlaceholderText = Translate(textBox.PlaceholderText);
            }

            if (control is DataGridView grid)
            {
                grid.RightToLeft = IsArabic ? RightToLeft.Yes : RightToLeft.No;
                grid.DefaultCellStyle.Alignment = IsArabic
                    ? DataGridViewContentAlignment.MiddleRight
                    : DataGridViewContentAlignment.MiddleLeft;
                grid.ColumnHeadersDefaultCellStyle.Alignment = IsArabic
                    ? DataGridViewContentAlignment.MiddleRight
                    : DataGridViewContentAlignment.MiddleLeft;
                foreach (DataGridViewColumn column in grid.Columns)
                {
                    column.HeaderText = Translate(column.HeaderText);
                }
            }

            if (control.HasChildren)
            {
                ApplyControls(control.Controls);
            }
        }
    }

    private static ContentAlignment LocalizeAlignment(ContentAlignment alignment) =>
        IsArabic
            ? alignment switch
            {
                ContentAlignment.TopLeft => ContentAlignment.TopRight,
                ContentAlignment.MiddleLeft => ContentAlignment.MiddleRight,
                ContentAlignment.BottomLeft => ContentAlignment.BottomRight,
                _ => alignment
            }
            : alignment switch
            {
                ContentAlignment.TopRight => ContentAlignment.TopLeft,
                ContentAlignment.MiddleRight => ContentAlignment.MiddleLeft,
                ContentAlignment.BottomRight => ContentAlignment.BottomLeft,
                _ => alignment
            };

    private static string Translate(string text)
    {
        if (IsArabic)
        {
            return Arabic.TryGetValue(text, out var translation) ? translation : text;
        }

        return Arabic.FirstOrDefault(entry => entry.Value == text).Key ?? text;
    }
}
