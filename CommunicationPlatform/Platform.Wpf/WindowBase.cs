using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Platform.Wpf
{
    /// <summary>
    /// WindowBase.xaml 的交互逻辑
    /// </summary>
    public class WindowBase : Window
    {
        #region 最大化尺寸修正

        private const int WM_GETMINMAXINFO = 0x0024;
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(FixMaximizedBounds);
        }

        // 无边框 + AllowsTransparency 的窗口，WPF 最大化时会按“窗口边框补偿”放大到屏幕外，
        // 导致右侧/底部被裁切并盖住任务栏；这里按显示器工作区重设最大化位置和尺寸
        private static IntPtr FixMaximizedBounds(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg != WM_GETMINMAXINFO)
                return IntPtr.Zero;

            var monitorInfo = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (!GetMonitorInfo(MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST), ref monitorInfo))
                return IntPtr.Zero;

            var info = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            var work = monitorInfo.rcWork;
            var screen = monitorInfo.rcMonitor;
            info.ptMaxPosition = new POINT(work.Left - screen.Left, work.Top - screen.Top);
            info.ptMaxSize = new POINT(work.Right - work.Left, work.Bottom - work.Top);
            Marshal.StructureToPtr(info, lParam, true);
            handled = true;
            return IntPtr.Zero;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;

            public POINT(int x, int y)
            {
                X = x;
                Y = y;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        #endregion 最大化尺寸修正

        #region 依赖属性

        /// <summary>
        /// 标题栏高度
        /// </summary>
        public static readonly DependencyProperty TitleBarHeightProperty = DependencyProperty.Register(
            nameof(TitleBarHeight), typeof(double), typeof(WindowBase), new PropertyMetadata(40.0));

        /// <summary>
        /// 是否显示最小化按钮
        /// </summary>
        public static readonly DependencyProperty ShowMinimizeButtonProperty =
            DependencyProperty.Register(nameof(ShowMinimizeButton), typeof(bool), typeof(WindowBase),
                new PropertyMetadata(true));

        /// <summary>
        /// 是否显示最大化按钮
        /// </summary>
        public static readonly DependencyProperty ShowMaximizeButtonProperty =
            DependencyProperty.Register(nameof(ShowMaximizeButton), typeof(bool), typeof(WindowBase),
                new PropertyMetadata(true));

        /// <summary>
        /// 标题文本
        /// </summary>
        public static readonly DependencyProperty TitleTextProperty =
            DependencyProperty.Register(nameof(TitleText), typeof(string), typeof(WindowBase),
                new PropertyMetadata(Properties.Resources.MainTitle));

        /// <summary>
        /// 图标
        /// </summary>
        public static readonly DependencyProperty IconDataProperty =
            DependencyProperty.Register(nameof(IconData), typeof(Geometry), typeof(WindowBase),
                new PropertyMetadata(null));

        #endregion 依赖属性

        #region 属性

        public double TitleBarHeight
        {
            get => (double)GetValue(TitleBarHeightProperty);
            set => SetValue(TitleBarHeightProperty, value);
        }

        public bool ShowMinimizeButton
        {
            get => (bool)GetValue(ShowMinimizeButtonProperty);
            set => SetValue(ShowMinimizeButtonProperty, value);
        }

        public bool ShowMaximizeButton
        {
            get => (bool)GetValue(ShowMaximizeButtonProperty);
            set => SetValue(ShowMaximizeButtonProperty, value);
        }

        public string TitleText
        {
            get => (string)GetValue(TitleTextProperty);
            set => SetValue(TitleTextProperty, value);
        }

        public Geometry IconData
        {
            get => (Geometry)GetValue(IconDataProperty);
            set => SetValue(IconDataProperty, value);
        }

        #endregion 属性

        #region 命令

        public DelegateCommand MinimizeCommand { get; }
        public DelegateCommand MaximizeCommand { get; }
        public DelegateCommand CloseCommand { get; }
        public DelegateCommand DragMoveCommand { get; }

        #endregion 命令

        public WindowBase()
        {
            // 注册命令
            MinimizeCommand = new DelegateCommand(OnMinimize);
            MaximizeCommand = new DelegateCommand(OnMaximize);
            CloseCommand = new DelegateCommand(OnClose);
            DragMoveCommand = new DelegateCommand(OnDragMove);

            // 默认窗口设置
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.ResizeMode = ResizeMode.CanResize;
            this.Background = Brushes.Transparent;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                // 双击标题栏最大化/还原
                MaximizeCommand.Execute();
            }
            else
            {
                // 拖动窗口
                DragMoveCommand.Execute();
            }
        }

        /// <summary>
        /// 显示消息提示
        /// </summary>
        public void ShowToast(string message)
        {
            // 可以在这里实现 toast 通知
            MessageBox.Show(message);
        }

        private void OnDragMove()
        {
            if (WindowState == WindowState.Maximized)
            {
                // 从最大化状态拖动时，先恢复正常大小
                var mousePos = Mouse.GetPosition(this);
                var screenPos = PointToScreen(mousePos);

                WindowState = WindowState.Normal;

                Left = screenPos.X - Width / 2;
                Top = screenPos.Y - TitleBarHeight / 2;
            }

            DragMove();
        }

        private void OnClose()
        {
            this.Close();
        }

        private void OnMaximize()
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
            }
            else
            {
                WindowState = WindowState.Maximized;
            }
        }

        private void OnMinimize()
        {
            WindowState = WindowState.Minimized;
        }

        private void WindowBase_Loaded(object sender, RoutedEventArgs e)
        {
            // 所有窗口加载时都执行这里
        }

        // 通用方法：所有子窗口可直接调用
        public void ShowMessage(string msg)
        {
            MessageBox.Show(msg);
        }
    }
}