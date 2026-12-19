//using System;
//using System.Collections.Generic;
//using System.Text;
//using System.Windows;
//using System.Windows.Controls;
//using System.Windows.Media;

//namespace Platform.Wpf
//{
//    /// <summary>
//    /// 使用附加属性格式化 DatePicker 的日期显示格式
//    /// </summary>
//    public class DatePickerDateFormat
//    {
//        public static string GetDateFormat(DependencyObject obj)
//        {
//            return (string)obj.GetValue(DateFormatProperty);
//        }

//        public static void SetDateFormat(DependencyObject obj, string value)
//        {
//            obj.SetValue(DateFormatProperty, value);
//        }

//        public static readonly DependencyProperty DateFormatProperty =
//            DependencyProperty.RegisterAttached(
//                "DateFormat",
//                typeof(string),
//                typeof(DatePickerDateFormat),
//                new PropertyMetadata("yyyy-MM-dd", OnDateFormatChanged));

//        private static void OnDateFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
//        {
//            if (d is DatePicker datePicker)
//            {
//                datePicker.Loaded += (s, args) =>
//                {
//                    var textBox = FindVisualChild<TextBox>(datePicker);
//                    if (textBox != null)
//                    {
//                        var binding = new System.Windows.Data.Binding("SelectedDate")
//                        {
//                            Source = datePicker,
//                            StringFormat = (string)e.NewValue,
//                            Mode = System.Windows.Data.BindingMode.TwoWay
//                        };
//                        textBox.SetBinding(TextBox.TextProperty, binding);
//                    }
//                };
//            }
//        }

//        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
//        {
//            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
//            {
//                var child = VisualTreeHelper.GetChild(parent, i);
//                if (child is T t) return t;
//                var result = FindVisualChild<T>(child);
//                if (result != null) return result;
//            }
//            return null;
//        }
//    }
//}