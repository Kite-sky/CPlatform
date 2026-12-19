using Platform.Client.ViewModels.UserControls;
using System.Windows;
using System.Windows.Controls;

namespace Platform.Client.Views.UserControls
{
    public partial class Monitor : UserControl, IDisposable
    {
        public Monitor()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private MonitorViewModel? ViewModel => DataContext as MonitorViewModel;

        // 切到其他标签页时暂停刷新，切回来继续；关闭标签页由 Dispose 彻底停止
        private void OnLoaded(object sender, RoutedEventArgs e) => ViewModel?.Start();

        private void OnUnloaded(object sender, RoutedEventArgs e) => ViewModel?.Stop();

        public void Dispose() => ViewModel?.Dispose();
    }
}
