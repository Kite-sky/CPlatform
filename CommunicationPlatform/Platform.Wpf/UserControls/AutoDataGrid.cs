using Platform.Wpf.Converters;
using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Platform.Wpf
{
    public class AutoDataGrid : DataGrid
    {
        #region 依赖属性

        /// <summary>
        /// 查看命令
        /// </summary>
        public ICommand ViewCommand
        {
            get => (ICommand)GetValue(ViewCommandProperty);
            set => SetValue(ViewCommandProperty, value);
        }

        public static readonly DependencyProperty ViewCommandProperty =
            DependencyProperty.Register(nameof(ViewCommand), typeof(ICommand), typeof(AutoDataGrid));

        /// <summary>
        /// 编辑命令
        /// </summary>
        public ICommand EditCommand
        {
            get => (ICommand)GetValue(EditCommandProperty);
            set => SetValue(EditCommandProperty, value);
        }

        public static readonly DependencyProperty EditCommandProperty =
            DependencyProperty.Register(nameof(EditCommand), typeof(ICommand), typeof(AutoDataGrid));

        /// <summary>
        /// 删除命令
        /// </summary>
        public new ICommand DeleteCommand
        {
            get => (ICommand)GetValue(DeleteCommandProperty);
            set => SetValue(DeleteCommandProperty, value);
        }

        public static readonly DependencyProperty DeleteCommandProperty =
            DependencyProperty.Register(nameof(DeleteCommand), typeof(ICommand), typeof(AutoDataGrid));

        /// <summary>
        /// 是否显示操作列
        /// </summary>
        public bool ShowActionColumn
        {
            get => (bool)GetValue(ShowActionColumnProperty);
            set => SetValue(ShowActionColumnProperty, value);
        }

        public static readonly DependencyProperty ShowActionColumnProperty =
            DependencyProperty.Register(nameof(ShowActionColumn), typeof(bool), typeof(AutoDataGrid),
                new PropertyMetadata(true, OnShowActionColumnChanged));

        #endregion 依赖属性

        #region 构造函数

        public AutoDataGrid()
        {
            // 默认设置
            AutoGenerateColumns = false;
            CanUserAddRows = false;
            CanUserDeleteRows = false;
            IsReadOnly = true;
            HeadersVisibility = DataGridHeadersVisibility.Column;
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
            HorizontalGridLinesBrush = new SolidColorBrush(Color.FromRgb(224, 224, 224));
            VerticalGridLinesBrush = Brushes.Transparent;
            BorderThickness = new Thickness(0);
            RowHeight = 36;
            FontSize = 14;
            Background = Brushes.White;

            // 加载完成后再生成列
            Loaded += AutoDataGrid_Loaded;
        }

        #endregion 构造函数

        #region 事件处理

        private void AutoDataGrid_Loaded(object sender, RoutedEventArgs e)
        {
            GenerateColumns();
        }

        private static void OnShowActionColumnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is AutoDataGrid grid)
            {
                grid.GenerateColumns();
            }
        }

        #endregion 事件处理

        #region 列生成逻辑

        /// <summary>
        /// 生成列
        /// </summary>
        private void GenerateColumns()
        {
            Columns.Clear();

            if (ItemsSource == null) return;

            // 获取数据项类型
            Type itemType = GetItemType();
            if (itemType == null) return;

            // 获取所有属性
            var properties = itemType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                // 检查 Browsable 特性
                var browsableAttr = property.GetCustomAttribute<BrowsableAttribute>();
                if (browsableAttr != null && !browsableAttr.Browsable)
                    continue;

                // 获取 Description 特性
                var descriptionAttr = property.GetCustomAttribute<DescriptionAttribute>();
                if (descriptionAttr == null)
                    continue;

                string header = descriptionAttr.Description;

                // 创建列
                if (property.PropertyType.IsEnum)
                {
                    Columns.Add(CreateEnumColumn(property, header));
                }
                else
                {
                    Columns.Add(CreateTextColumn(property, header));
                }
            }

            // 添加操作列
            if (ShowActionColumn)
            {
                AddActionColumn();
            }
        }

        /// <summary>
        /// 获取数据项类型
        /// </summary>
        private Type GetItemType()
        {
            if (ItemsSource is IList list && list.Count > 0)
            {
                return list[0].GetType();
            }

            foreach (var item in ItemsSource)
            {
                return item.GetType();
            }

            return null;
        }

        /// <summary>
        /// 创建文本列
        /// </summary>
        private DataGridColumn CreateTextColumn(PropertyInfo property, string header)
        {
            var binding = new System.Windows.Data.Binding(property.Name)
            {
                Mode = System.Windows.Data.BindingMode.OneWay
            };

            // 为 DateTime 类型添加格式化
            if (property.PropertyType == typeof(DateTime) ||
                property.PropertyType == typeof(DateTime?))
            {
                binding.StringFormat = "yyyy-MM-dd"; // 日期格式
            }
            else if (property.PropertyType == typeof(decimal) ||
                     property.PropertyType == typeof(decimal?) ||
                     property.PropertyType == typeof(double) ||
                     property.PropertyType == typeof(double?) ||
                     property.PropertyType == typeof(float) ||
                     property.PropertyType == typeof(float?))
            {
                binding.StringFormat = "F2"; // 数字格式：保留2位小数
            }

            return new DataGridTextColumn
            {
                Header = header,
                Binding = binding
            };
        }

        /// <summary>
        /// 创建枚举列
        /// </summary>
        private DataGridColumn CreateEnumColumn(PropertyInfo property, string header)
        {
            var factory = new FrameworkElementFactory(typeof(TextBlock));
            factory.SetBinding(TextBlock.TextProperty,
                new System.Windows.Data.Binding(property.Name)
                {
                    Converter = new EnumDescriptionConverter()
                });

            return new DataGridTemplateColumn
            {
                Header = header,
                CellTemplate = new DataTemplate { VisualTree = factory }
            };
        }

        /// <summary>
        /// 添加操作列
        /// </summary>
        private void AddActionColumn()
        {
            var actionColumn = new DataGridTemplateColumn
            {
                Header = "操作",
                Width = new DataGridLength(180)
            };

            var cellTemplate = new DataTemplate();
            var stackPanel = new FrameworkElementFactory(typeof(StackPanel));
            stackPanel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
            stackPanel.SetValue(StackPanel.HorizontalAlignmentProperty, HorizontalAlignment.Center);

            // 详情按钮
            if (ViewCommand != null)
            {
                var viewBtn = CreateButton("详情", Brushes.LightBlue, Brushes.DarkBlue);
                viewBtn.SetBinding(Button.CommandProperty, new System.Windows.Data.Binding("ViewCommand")
                { Source = this });
                viewBtn.SetBinding(Button.CommandParameterProperty, new System.Windows.Data.Binding());
                stackPanel.AppendChild(viewBtn);
            }

            // 编辑按钮
            if (EditCommand != null)
            {
                var editBtn = CreateButton("编辑", Brushes.LightGreen, Brushes.DarkGreen);
                editBtn.SetBinding(Button.CommandProperty, new System.Windows.Data.Binding("EditCommand")
                { Source = this });
                editBtn.SetBinding(Button.CommandParameterProperty, new System.Windows.Data.Binding());
                stackPanel.AppendChild(editBtn);
            }

            // 删除按钮
            if (DeleteCommand != null)
            {
                var deleteBtn = CreateButton("删除", Brushes.LightPink, Brushes.DarkRed);
                deleteBtn.SetBinding(Button.CommandProperty, new System.Windows.Data.Binding("DeleteCommand")
                { Source = this });
                deleteBtn.SetBinding(Button.CommandParameterProperty, new System.Windows.Data.Binding());
                stackPanel.AppendChild(deleteBtn);
            }

            cellTemplate.VisualTree = stackPanel;
            actionColumn.CellTemplate = cellTemplate;

            Columns.Add(actionColumn);
        }

        /// <summary>
        /// 创建按钮
        /// </summary>
        private FrameworkElementFactory CreateButton(string content, Brush background, Brush foreground)
        {
            var button = new FrameworkElementFactory(typeof(Button));
            button.SetValue(Button.ContentProperty, content);
            button.SetValue(Button.WidthProperty, 55.0);
            button.SetValue(Button.HeightProperty, 26.0);
            button.SetValue(Button.MarginProperty, new Thickness(2));
            button.SetValue(Button.FontSizeProperty, 12.0);
            button.SetValue(Button.CursorProperty, Cursors.Hand);
            button.SetValue(Button.BackgroundProperty, background);
            button.SetValue(Button.ForegroundProperty, foreground);
            return button;
        }

        #endregion 列生成逻辑
    }
}