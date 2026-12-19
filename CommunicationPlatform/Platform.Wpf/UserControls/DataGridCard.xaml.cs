using System.Collections;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;

namespace Platform.Wpf
{
    /// <summary>
    /// 卡片式表格：工具栏插槽 + 可编辑表格（双击进入编辑、复选框多选）+ 空状态 + 分页栏。
    /// 分页栏绑定 <see cref="Pager"/>，约定其提供 TotalCount、PageIndex、TotalPages、PageSize、
    /// PageSizeOptions、PageNumbers、JumpPage 以及 First/Prev/Next/Last/GoTo/JumpPage 命令；
    /// Pager 为空时分页栏自动隐藏。
    /// </summary>
    [ContentProperty(nameof(Columns))]
    public partial class DataGridCard : UserControl
    {
        #region 依赖属性

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(DataGridCard));

        public static readonly DependencyProperty SelectedItemProperty =
            DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(DataGridCard),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public static readonly DependencyProperty ToolbarLeftProperty =
            DependencyProperty.Register(nameof(ToolbarLeft), typeof(object), typeof(DataGridCard));

        public static readonly DependencyProperty ToolbarRightProperty =
            DependencyProperty.Register(nameof(ToolbarRight), typeof(object), typeof(DataGridCard));

        public static readonly DependencyProperty EmptyTextProperty =
            DependencyProperty.Register(nameof(EmptyText), typeof(string), typeof(DataGridCard),
                new PropertyMetadata("暂无数据"));

        public static readonly DependencyProperty EmptyIconProperty =
            DependencyProperty.Register(nameof(EmptyIcon), typeof(PackIconKind), typeof(DataGridCard),
                new PropertyMetadata(PackIconKind.Database));

        /// <summary>分页数据源（页面 ViewModel 里的分页对象），为空时隐藏分页栏</summary>
        public static readonly DependencyProperty PagerProperty =
            DependencyProperty.Register(nameof(Pager), typeof(object), typeof(DataGridCard));

        /// <summary>工具栏中间弹性区，适合承载筛选药丸等需要按可用宽度换行的内容</summary>
        public static readonly DependencyProperty ToolbarCenterProperty =
            DependencyProperty.Register(nameof(ToolbarCenter), typeof(object), typeof(DataGridCard));

        /// <summary>冻结的业务列数（不含控件内置的选择列）；0 表示不冻结</summary>
        public static readonly DependencyProperty FrozenColumnCountProperty =
            DependencyProperty.Register(nameof(FrozenColumnCount), typeof(int), typeof(DataGridCard),
                new PropertyMetadata(0, OnFrozenColumnCountChanged));

        /// <summary>整表只读：关闭行内编辑，仅保留选择与滚动</summary>
        public static readonly DependencyProperty IsReadOnlyProperty =
            DependencyProperty.Register(nameof(IsReadOnly), typeof(bool), typeof(DataGridCard),
                new PropertyMetadata(false));

        /// <summary>是否允许点击列头排序；分页表格只排当前页，建议关闭</summary>
        public static readonly DependencyProperty CanUserSortColumnsProperty =
            DependencyProperty.Register(nameof(CanUserSortColumns), typeof(bool), typeof(DataGridCard),
                new PropertyMetadata(true));

        #endregion 依赖属性

        #region 属性

        public IEnumerable? ItemsSource
        {
            get => (IEnumerable?)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public object? SelectedItem
        {
            get => GetValue(SelectedItemProperty);
            set => SetValue(SelectedItemProperty, value);
        }

        public object? ToolbarLeft
        {
            get => GetValue(ToolbarLeftProperty);
            set => SetValue(ToolbarLeftProperty, value);
        }

        public object? ToolbarRight
        {
            get => GetValue(ToolbarRightProperty);
            set => SetValue(ToolbarRightProperty, value);
        }

        public string EmptyText
        {
            get => (string)GetValue(EmptyTextProperty);
            set => SetValue(EmptyTextProperty, value);
        }

        public PackIconKind EmptyIcon
        {
            get => (PackIconKind)GetValue(EmptyIconProperty);
            set => SetValue(EmptyIconProperty, value);
        }

        public object? Pager
        {
            get => GetValue(PagerProperty);
            set => SetValue(PagerProperty, value);
        }

        public object? ToolbarCenter
        {
            get => GetValue(ToolbarCenterProperty);
            set => SetValue(ToolbarCenterProperty, value);
        }

        public int FrozenColumnCount
        {
            get => (int)GetValue(FrozenColumnCountProperty);
            set => SetValue(FrozenColumnCountProperty, value);
        }

        public bool IsReadOnly
        {
            get => (bool)GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        public bool CanUserSortColumns
        {
            get => (bool)GetValue(CanUserSortColumnsProperty);
            set => SetValue(CanUserSortColumnsProperty, value);
        }

        /// <summary>由外部填充的业务列；复选框选择列由控件内置在最左侧。</summary>
        public ObservableCollection<DataGridColumn> Columns { get; } = new();

        /// <summary>当前勾选（选中）的行，可直接作为批量操作命令的参数。</summary>
        public IList SelectedItems => PART_Grid.SelectedItems;

        #endregion 属性

        private readonly DataGridTemplateColumn _selectionColumn;

        public DataGridCard()
        {
            InitializeComponent();
            _selectionColumn = new DataGridTemplateColumn
            {
                Width = new DataGridLength(48),
                // 窗口变窄时 DataGrid 会把列压到 MinWidth（默认 20，减去单元格内边距后勾选框只剩几像素）；
                // 锁死最小宽，保证选择列始终能完整显示复选框
                MinWidth = 48,
                IsReadOnly = true,
                HeaderTemplate = (DataTemplate)FindResource("SelectionHeaderTemplate"),
                CellTemplate = (DataTemplate)FindResource("SelectionCellTemplate"),
            };
            SyncColumns();
            Columns.CollectionChanged += (_, _) => SyncColumns();
        }

        /// <summary>选中指定行、滚动到可见位置并进入第一个可编辑列的编辑态。</summary>
        public void BeginEditItem(object item)
        {
            PART_Grid.SelectedItem = item;
            PART_Grid.ScrollIntoView(item);
            var editColumn = PART_Grid.Columns.FirstOrDefault(c => !c.IsReadOnly);
            if (editColumn == null)
                return;

            PART_Grid.CurrentCell = new DataGridCellInfo(item, editColumn);
            PART_Grid.Focus();
            PART_Grid.BeginEdit();
        }

        private void SyncColumns()
        {
            PART_Grid.Columns.Clear();
            PART_Grid.Columns.Add(_selectionColumn);
            foreach (var column in Columns)
                PART_Grid.Columns.Add(column);

            ApplyFrozenColumnCount();
        }

        private static void OnFrozenColumnCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
            => ((DataGridCard)d).ApplyFrozenColumnCount();

        /// <summary>业务冻结数要顺延内置选择列，并夹在列总数内</summary>
        private void ApplyFrozenColumnCount()
        {
            var count = FrozenColumnCount <= 0 ? 0 : FrozenColumnCount + 1;
            PART_Grid.FrozenColumnCount = Math.Min(count, PART_Grid.Columns.Count);
        }

        private void SelectAllCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox { IsChecked: true })
                PART_Grid.SelectAll();
            else
                PART_Grid.UnselectAll();
        }

        // 记录按下前的勾选状态：DataGrid 会在按下时先选中行（复选框随绑定勾上），
        // 松开时复选框再取反，两次切换相互抵消，导致点击后仍是未选中
        private bool _rowCheckStateOnMouseDown;
        // 单击行会把其它选中项清空（Extended 模式的默认行为），
        // 这里记录按下前的选中集，Click 时恢复，使勾选框可以多选
        private List<object> _selectedRowsOnMouseDown = new();

        private void RowCheckBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is CheckBox checkBox)
            {
                _rowCheckStateOnMouseDown = checkBox.IsChecked != true;
                _selectedRowsOnMouseDown = PART_Grid.SelectedItems.Cast<object>().ToList();
            }
        }

        private void RowCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not CheckBox checkBox)
                return;

            if (ItemsControl.ContainerFromElement(PART_Grid, checkBox) is DataGridRow row)
            {
                foreach (var item in _selectedRowsOnMouseDown)
                    if (!ReferenceEquals(item, row.Item))
                        PART_Grid.SelectedItems.Add(item);

                row.IsSelected = _rowCheckStateOnMouseDown;
            }

            // SetCurrentValue 保留 IsChecked 上的 TwoWay 绑定
            checkBox.SetCurrentValue(ToggleButton.IsCheckedProperty, _rowCheckStateOnMouseDown);
        }

        private void PART_Grid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectAll = FindSelectAllCheckBox();
            selectAll?.SetCurrentValue(
                ToggleButton.IsCheckedProperty,
                PART_Grid.Items.Count > 0 && PART_Grid.SelectedItems.Count == PART_Grid.Items.Count);
        }

        private CheckBox? FindSelectAllCheckBox()
        {
            return Find(PART_Grid);

            static CheckBox? Find(DependencyObject node)
            {
                for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                {
                    var child = VisualTreeHelper.GetChild(node, i);
                    if (child is CheckBox { ToolTip: "全选" } checkBox)
                        return checkBox;

                    var nested = Find(child);
                    if (nested != null)
                        return nested;
                }

                return null;
            }
        }

        // 鼠标单击会在按下时以 EditingEventArgs 为空的方式触发编辑，因此只放行双击；
        // 键盘 F2、程序化 BeginEdit（左键未按下）不受影响
        private void PART_Grid_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            if (e.EditingEventArgs is MouseButtonEventArgs { ClickCount: >= 2 })
                return;

            if (e.EditingEventArgs == null && Mouse.LeftButton != MouseButtonState.Pressed)
                return;

            e.Cancel = true;
        }
    }
}
