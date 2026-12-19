using System.Windows.Controls;

namespace Platform.Client.Views.UserControls
{
    /// <summary>
    /// 编辑信号弹窗视图，由 Prism DialogService 装入 DialogWindow 显示。
    /// DataContext 是注册的 SignalEditDialogViewModel。
    /// </summary>
    public partial class SignalEditDialog : UserControl
    {
        public SignalEditDialog()
        {
            InitializeComponent();
            // 让 Esc 快捷键生效：弹窗打开后把键盘焦点收回内容本身
            Loaded += (_, _) => Focus();
        }
    }
}
