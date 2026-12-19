using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Platform.Wpf
{
    /// <summary>
    /// TableView.xaml 的交互逻辑
    /// </summary>
    public partial class TableView : UserControl
    {
        #region 依赖属性

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(TableView),
                new PropertyMetadata(null));

        public static readonly DependencyProperty SelectAllProperty =
            DependencyProperty.Register(nameof(SelectAll), typeof(bool), typeof(TableView),
                new PropertyMetadata(false));

        public static readonly DependencyProperty AutoGenerateColumnsProperty =
            DependencyProperty.Register(nameof(AutoGenerateColumns), typeof(bool), typeof(TableView),
                new PropertyMetadata(true));

        public static readonly DependencyProperty ViewCommandProperty =
            DependencyProperty.Register(nameof(ViewCommand), typeof(ICommand), typeof(TableView));

        public static readonly DependencyProperty EditCommandProperty =
            DependencyProperty.Register(nameof(EditCommand), typeof(ICommand), typeof(TableView));

        public static readonly DependencyProperty DeleteCommandProperty =
            DependencyProperty.Register(nameof(DeleteCommand), typeof(ICommand), typeof(TableView));

        public static readonly DependencyProperty HasVerticalScrollProperty =
            DependencyProperty.Register(nameof(HasVerticalScroll), typeof(bool), typeof(TableView),
                new PropertyMetadata(true));

        #endregion 依赖属性

        #region 属性

        public IEnumerable ItemsSource
        {
            get => (IEnumerable)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public bool SelectAll
        {
            get => (bool)GetValue(SelectAllProperty);
            set => SetValue(SelectAllProperty, value);
        }

        public bool AutoGenerateColumns
        {
            get => (bool)GetValue(AutoGenerateColumnsProperty);
            set => SetValue(AutoGenerateColumnsProperty, value);
        }

        public ICommand ViewCommand
        {
            get => (ICommand)GetValue(ViewCommandProperty);
            set => SetValue(ViewCommandProperty, value);
        }

        public ICommand EditCommand
        {
            get => (ICommand)GetValue(EditCommandProperty);
            set => SetValue(EditCommandProperty, value);
        }

        public ICommand DeleteCommand
        {
            get => (ICommand)GetValue(DeleteCommandProperty);
            set => SetValue(DeleteCommandProperty, value);
        }

        public bool HasVerticalScroll
        {
            get => (bool)GetValue(HasVerticalScrollProperty);
            set => SetValue(HasVerticalScrollProperty, value);
        }

        #endregion 属性

        public TableView()
        {
            InitializeComponent();
            Loaded += TableView_Loaded;
        }

        private void TableView_Loaded(object sender, RoutedEventArgs e)
        {
            // 初始化滚动条范围
            UpdateScrollBarRange();
        }

        #region 事件处理

        /// <summary>
        /// 全选复选框选中
        /// </summary>
        private void HeaderCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            SetAllSelected(true);
        }

        /// <summary>
        /// 全选复选框取消选中
        /// </summary>
        private void HeaderCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            SetAllSelected(false);
        }

        /// <summary>
        /// 设置所有行的选中状态
        /// </summary>
        private void SetAllSelected(bool isSelected)
        {
            if (ItemsSource == null) return;

            foreach (var item in ItemsSource)
            {
                var property = item.GetType().GetProperty("IsSelected");
                if (property != null && property.CanWrite)
                {
                    property.SetValue(item, isSelected);
                }
            }
        }

        /// <summary>
        /// 中间区域滚动同步
        /// </summary>
        private void CenterScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // 同步垂直滚动位置
            if (e.VerticalChange != 0)
            {
                double offset = CenterScrollViewer.VerticalOffset;
                ScrollDataGridToOffset(LeftFixedGrid, offset);
                ScrollDataGridToOffset(RightFixedGrid, offset);
            }
        }

        /// <summary>
        /// 垂直滚动条值变更
        /// </summary>
        private void VerticalScrollBar_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            double offset = e.NewValue;
            CenterScrollViewer.ScrollToVerticalOffset(offset);
            ScrollDataGridToOffset(LeftFixedGrid, offset);
            ScrollDataGridToOffset(RightFixedGrid, offset);
        }

        /// <summary>
        /// 滚动DataGrid到指定位置
        /// </summary>
        private void ScrollDataGridToOffset(DataGrid dataGrid, double offset)
        {
            var scrollViewer = GetScrollViewer(dataGrid);
            if (scrollViewer != null)
            {
                scrollViewer.ScrollToVerticalOffset(offset);
            }
        }

        /// <summary>
        /// 获取DataGrid内部的ScrollViewer
        /// </summary>
        private ScrollViewer GetScrollViewer(UIElement element)
        {
            if (element == null) return null;

            if (element is ScrollViewer scrollViewer)
            {
                return scrollViewer;
            }

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            {
                var child = VisualTreeHelper.GetChild(element, i);
                var result = GetScrollViewer(child as UIElement);
                if (result != null) return result;
            }

            return null;
        }

        /// <summary>
        /// 更新滚动条范围
        /// </summary>
        private void UpdateScrollBarRange()
        {
            if (ItemsSource == null) return;

            var count = 0;
            foreach (var _ in ItemsSource) count++;

            double maxOffset = Math.Max(0, count * 25 - MainGrid.ActualHeight);
            VerticalScrollBar.Maximum = maxOffset;
            HasVerticalScroll = maxOffset > 0;
        }

        #endregion 事件处理
    }
}