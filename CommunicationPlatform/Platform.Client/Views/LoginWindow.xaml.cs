using Platform.Client.ViewModels;
using Platform.Wpf;
using System.Windows;
using System.Windows.Input;

namespace Platform.Client.Views
{
    public partial class LoginWindow : WindowBase
    {
        private LoginViewModel? _subscribedVm;

        public LoginWindow()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;
        }

        private LoginViewModel? ViewModel => DataContext as LoginViewModel;

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // Prism 的 AutoWireViewModel 在 InitializeComponent 期间就设置了 DataContext，
            // 那时 DataContextChanged 还没订阅，因此在 Loaded 时补一次订阅
            Subscribe(ViewModel);
            AccountBox.Focus();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e) => Subscribe(e.NewValue as LoginViewModel);

        /// <summary>只订阅当前的 ViewModel，避免重复或漏订阅</summary>
        private void Subscribe(LoginViewModel? vm)
        {
            if (ReferenceEquals(_subscribedVm, vm)) return;
            if (_subscribedVm != null) _subscribedVm.LoginSucceeded -= OnLoginSucceeded;
            _subscribedVm = vm;
            if (_subscribedVm != null) _subscribedVm.LoginSucceeded += OnLoginSucceeded;
        }

        /// <summary>登录成功：关闭登录窗口，由 App 继续显示主窗口</summary>
        private void OnLoginSucceeded() => Close();

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // PasswordBox.Password 不是依赖属性，不能直接绑定，这里同步到 ViewModel
            if (ViewModel != null) ViewModel.Password = PasswordBox.Password;
        }

        /// <summary>无标题栏：按住左侧品牌面板可拖动窗口</summary>
        private void BrandPanel_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }
    }
}
