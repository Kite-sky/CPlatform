using System.Windows;

namespace Platform.Wpf
{
    internal static class TextBoxHelper
    {
        // 注册一个附加属性
        public static readonly DependencyProperty PlaceholderProperty =
            DependencyProperty.RegisterAttached(
                "Placeholder",
                typeof(string),
                typeof(TextBoxHelper),
                new PropertyMetadata());

        public static string GetPlaceholder(DependencyObject d)
       => (string)d.GetValue(PlaceholderProperty);

        public static void SetPlaceholder(DependencyObject d, string value)
            => d.SetValue(PlaceholderProperty, value);
    }
}