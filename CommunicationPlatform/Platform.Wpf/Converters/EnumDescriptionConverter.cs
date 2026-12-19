using System.ComponentModel;
using System.Reflection;

namespace Platform.Wpf.Converters
{
    /// <summary>
    /// 枚举 Description 转换器
    /// </summary>
    public class EnumDescriptionConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null) return string.Empty;

            var enumValue = value as Enum;
            if (enumValue == null) return value.ToString() ?? string.Empty;

            var field = enumValue.GetType().GetField(enumValue.ToString());
            if (field == null) return enumValue.ToString();

            var attribute = field.GetCustomAttribute<DescriptionAttribute>();
            return attribute?.Description ?? enumValue.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}