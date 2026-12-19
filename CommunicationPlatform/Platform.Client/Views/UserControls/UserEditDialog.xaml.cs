using System.Windows.Controls;
using Platform.Client.ViewModels.UserControls;

namespace Platform.Client.Views.UserControls
{
    /// <summary>UserEditDialog.xaml 的交互逻辑：PasswordBox 无法直接绑定，事件回写 VM</summary>
    public partial class UserEditDialog : UserControl
    {
        public UserEditDialog()
        {
            InitializeComponent();
            PwdInitial.PasswordChanged += (_, _) => SyncPassword();
            PwdConfirm.PasswordChanged += (_, _) => SyncPassword();
        }

        private void SyncPassword()
        {
            if (DataContext is UserEditDialogViewModel vm)
            {
                vm.InitialPassword = PwdInitial.Password;
                vm.ConfirmPassword = PwdConfirm.Password;
            }
        }
    }
}
