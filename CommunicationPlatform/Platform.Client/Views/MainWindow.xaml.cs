using Platform.Client.ViewModels;
using Platform.Wpf;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Platform.Client.Views
{
    public partial class MainWindow : WindowBase
    {
        /// <summary>
        /// 标题栏按下时的屏幕坐标；移动超过系统拖动阈值才真正拖动窗口，
        /// 避免按下即 DragMove 把双击的第二下吞掉。
        /// </summary>
        private Point? _titleBarDragStart;

        /// <summary>当前订阅的 ViewModel，避免重复订阅退出登录事件</summary>
        private MainWindowViewModel? _subscribedVm;

        /// <summary>
        /// 鼠标离开登录人后的延迟收起：留出从用户名移到下拉菜单的时间，
        /// 避免经过缝隙时菜单闪一下又消失。
        /// </summary>
        private readonly DispatcherTimer _userMenuCloseTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };

        public MainWindow()
        {
            InitializeComponent();
            // 自定义定位：菜单整体水平居中于登录人区域，垂直贴在下方
            UserMenuPopup.Placement = PlacementMode.Custom;
            UserMenuPopup.CustomPopupPlacementCallback = CenterMenuUnderUserChip;
            _userMenuCloseTimer.Tick += OnUserMenuCloseTick;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // AutoWireViewModel 在 InitializeComponent 期间就设了 DataContext，Loaded 时补订阅
            Subscribe(DataContext as MainWindowViewModel);
            (DataContext as MainWindowViewModel)?.RefreshSession();
        }

        private void Subscribe(MainWindowViewModel? vm)
        {
            if (ReferenceEquals(_subscribedVm, vm)) return;

            if (_subscribedVm != null)
            {
                _subscribedVm.UserMenuCloseRequested -= OnUserMenuCloseRequested;
                _subscribedVm.LogoutRequested -= OnLogoutRequested;
            }

            _subscribedVm = vm;

            if (_subscribedVm != null)
            {
                _subscribedVm.UserMenuCloseRequested += OnUserMenuCloseRequested;
                _subscribedVm.LogoutRequested += OnLogoutRequested;
            }
        }

        private void UserChip_MouseEnter(object sender, MouseEventArgs e)
        {
            _userMenuCloseTimer.Stop();
            UserMenuPopup.IsOpen = true;
        }

        private void UserChip_MouseLeave(object sender, MouseEventArgs e) => ScheduleUserMenuClose();

        private void UserMenuCard_MouseEnter(object sender, MouseEventArgs e) => _userMenuCloseTimer.Stop();

        private void UserMenuCard_MouseLeave(object sender, MouseEventArgs e) => ScheduleUserMenuClose();

        private void ScheduleUserMenuClose()
        {
            _userMenuCloseTimer.Stop();
            _userMenuCloseTimer.Start();
        }

        private void OnUserMenuCloseTick(object? sender, EventArgs e)
        {
            _userMenuCloseTimer.Stop();
            // 鼠标可能停在用户名与菜单之间的空隙里，两边都不悬停才收起
            if (!UserChip.IsMouseOver && !UserMenuCard.IsMouseOver)
                UserMenuPopup.IsOpen = false;
        }

        /// <summary>菜单项命令执行后要求收起下拉菜单</summary>
        private void OnUserMenuCloseRequested()
        {
            _userMenuCloseTimer.Stop();
            UserMenuPopup.IsOpen = false;
        }

        /// <summary>
        /// 退出登录由 ViewModel 命令发起：这里先隐藏主窗口，旧页面不留在屏幕上；
        /// 登录成功则刷新会话和工作台后重新显示，直接关闭登录窗则退出程序。
        /// </summary>
        private void OnLogoutRequested()
        {
            _userMenuCloseTimer.Stop();
            UserMenuPopup.IsOpen = false;
            Hide();

            if (Application.Current is not App app || !app.ShowLogin())
            {
                Close();
                return;
            }

            _subscribedVm?.RefreshSession();
            Show();
            Activate();
        }

        /// <summary>
        /// 按弹层和目标区域的实际尺寸计算位置，登录人文字长度变化时也保持居中。
        /// 回调拿到的 popupSize 不含子元素外边距（阴影预留区），需要补上才能按卡片居中。
        /// </summary>
        private CustomPopupPlacement[] CenterMenuUnderUserChip(Size popupSize, Size targetSize, Point offset)
        {
            var margin = UserMenuCard.Margin;
            var totalWidth = popupSize.Width + margin.Left + margin.Right;
            var x = (targetSize.Width - totalWidth) / 2;
            var y = targetSize.Height + 3;
            return new[] { new CustomPopupPlacement(new Point(x, y), PopupPrimaryAxis.Horizontal) };
        }

        private void TitleBar_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (IsInteractiveSource(e.OriginalSource)) return;

            if (e.ClickCount == 2)
            {
                // 双击标题栏空白处（含菜单右侧空白）最大化/还原
                _titleBarDragStart = null;
                MaximizeCommand.Execute();
                e.Handled = true;
                return;
            }

            if (e.ClickCount == 1 && sender is UIElement element)
            {
                _titleBarDragStart = element.PointToScreen(e.GetPosition(element));
            }
        }

        private void TitleBar_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (_titleBarDragStart is not Point start || e.LeftButton != MouseButtonState.Pressed) return;
            if (sender is not UIElement element) return;

            var current = element.PointToScreen(e.GetPosition(element));
            if (Math.Abs(current.X - start.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(current.Y - start.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }

            _titleBarDragStart = null;
            DragMoveCommand.Execute();
        }

        private void TitleBar_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _titleBarDragStart = null;
        }

        /// <summary>
        /// 点击落在菜单项、按钮等可交互元素上时，不当作标题栏空白处理。
        /// </summary>
        private static bool IsInteractiveSource(object source)
        {
            DependencyObject? current = source as DependencyObject;
            while (current != null)
            {
                if (current is MenuItem || current is ButtonBase) return true;
                current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(current)
                    : LogicalTreeHelper.GetParent(current);
            }

            return false;
        }
    }
}
