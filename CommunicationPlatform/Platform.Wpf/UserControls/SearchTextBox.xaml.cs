using MaterialDesignThemes.Wpf;
using System.Windows;
using System.Windows.Controls;

namespace Platform.Wpf
{
    /// <summary>
    /// SearchTextBox.xaml 的交互逻辑
    /// 外观沿用 MaterialDesign 描边输入框，与同一行的 ComboBox 保持一致的尺寸与风格
    /// </summary>
    public partial class SearchTextBox : UserControl
    {
        public SearchTextBox()
        {
            InitializeComponent();
            ApplyHint();
        }

        /// <summary>浮动标签文字（例如“设备名称”），为空时退回 Placeholder</summary>
        public string Label
        {
            get => (string)GetValue(LabelProperty);
            set => SetValue(LabelProperty, value);
        }

        public static readonly DependencyProperty LabelProperty =
            DependencyProperty.Register(nameof(Label), typeof(string), typeof(SearchTextBox),
                new PropertyMetadata(string.Empty, (s, _) => ((SearchTextBox)s).ApplyHint()));

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(nameof(Text), typeof(string), typeof(SearchTextBox),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>未设置 Label 时用作浮动标签的备用文字</summary>
        public string Placeholder
        {
            get => (string)GetValue(PlaceholderTextProperty);
            set => SetValue(PlaceholderTextProperty, value);
        }

        public static readonly DependencyProperty PlaceholderTextProperty =
            DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(SearchTextBox),
                new PropertyMetadata(string.Empty, (s, _) => ((SearchTextBox)s).ApplyHint()));

        /// <summary>是否显示左侧搜索图标</summary>
        public bool ShowIcon
        {
            get => (bool)GetValue(ShowIconProperty);
            set => SetValue(ShowIconProperty, value);
        }

        public static readonly DependencyProperty ShowIconProperty =
            DependencyProperty.Register(nameof(ShowIcon), typeof(bool), typeof(SearchTextBox),
                new PropertyMetadata(true));

        /// <summary>Hint 不是依赖属性，Label / Placeholder 变化时手动同步到主题的 HintAssist</summary>
        private void ApplyHint()
        {
            if (PART_TextBox == null) return;

            var hint = string.IsNullOrWhiteSpace(Label) ? Placeholder : Label;
            HintAssist.SetHint(PART_TextBox, hint);
        }
    }
}
