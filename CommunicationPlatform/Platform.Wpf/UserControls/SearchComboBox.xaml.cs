using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Platform.Wpf
{
    /// <summary>
    /// SearchComboBox.xaml 的交互逻辑
    /// </summary>
    public partial class SearchComboBox : UserControl
    {
        public string Placeholder
        {
            get => (string)GetValue(PlaceholderTextProperty);
            set => SetValue(PlaceholderTextProperty, value);
        }

        public static readonly DependencyProperty PlaceholderTextProperty =
            DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(SearchComboBox));

        public Type EnumType
        {
            get => (Type)GetValue(EnumTypeProperty);
            set => SetValue(EnumTypeProperty, value);
        }

        public static readonly DependencyProperty EnumTypeProperty =
            DependencyProperty.Register(nameof(EnumType), typeof(Type), typeof(SearchComboBox),
                new FrameworkPropertyMetadata(null, OnEnumTypeChanged));

        /// <summary>
        /// 选中的枚举值（双向绑定）
        /// </summary>
        public Enum SelectedEnum
        {
            get => (Enum)GetValue(SelectedEnumProperty);
            set => SetValue(SelectedEnumProperty, value);
        }

        public static readonly DependencyProperty SelectedEnumProperty =
            DependencyProperty.Register(
                nameof(SelectedEnum),
                typeof(Enum),
                typeof(SearchComboBox),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedEnumChanged));

        public SearchComboBox()
        {
            InitializeComponent();
        }

        private static void OnSelectedEnumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            throw new NotImplementedException();
        }

        // 枚举改变 → 自动加载枚举列表时
        private static void OnEnumTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not SearchComboBox ctrl) return;
            if (e.NewValue is not Type enumType || !enumType.IsEnum) return;
            var cbox = ctrl.Template.FindName("PART_ComboBox", ctrl) as ComboBox;
            if (cbox != null)
            {
                cbox.ItemsSource = Enum.GetValues(enumType).Cast<Enum>().ToList();
            }
        }
    }
}