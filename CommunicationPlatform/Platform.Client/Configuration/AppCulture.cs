using System.Globalization;

namespace Platform.Client.Configuration
{
    /// <summary>
    /// 应用级中文区域设置：日期显示为“2026年11月10日”，每周从周一开始。
    /// </summary>
    public static class AppCulture
    {
        public static void Apply()
        {
            var culture = (CultureInfo)CultureInfo.GetCultureInfo("zh-CN").Clone();
            culture.DateTimeFormat.ShortDatePattern = "yyyy年M月d日";
            culture.DateTimeFormat.FirstDayOfWeek = DayOfWeek.Monday;

            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
    }
}
