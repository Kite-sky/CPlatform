using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using Platform.Client.Models.Entity;
using Platform.Model.Model;
using Platform.Model.Repository;
using Platform.Wpf;
using PropertyChanged;
using System.Collections;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq.Expressions;
using System.Text;

namespace Platform.Client.ViewModels.UserControls
{
    /// <summary>
    /// 设备类型页：分页列表 + 查询/重置 + 添加/编辑（弹窗只写回行）+ 删除/批量删除 + 导入/导出。
    /// 与信号配置页一致：新增、修改先留在界面上，由工具栏「保存」统一提交数据库；删除立即写库。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    internal class DeviceTypeViewModel : BindableBase
    {
        private static readonly (string Name, string Code, string Description)[] DefaultTypes =
        {
            ("水冷机", "chiller", "发动机冷却系统"),
            ("高压电源", "power_supply", "高压直流供电"),
            ("采集卡", "daq_card", "模拟量与数字量采集"),
            ("变频器", "inverter", "电机转速控制"),
            ("CAN 卡", "can_card", "CAN 总线通信"),
            ("台架", "test_bench", "测试台架控制"),
            ("NVH", "nvh", "振动噪声采集"),
            ("低压电源", "low_voltage", "低压直流供电"),
        };

        private readonly IRepositoryBase<DeviceType> _repository;
        private readonly IDialogService _dialogService;

        // 当前生效的查询条件快照：点击查询时更新，翻页沿用
        private Expression<Func<DeviceType, bool>> _filter = _ => true;

        // 新增但尚未入库的行
        private readonly HashSet<DeviceTypeRow> _newTypes = new();

        // 已修改（含新增）尚未保存的行
        private readonly HashSet<DeviceTypeRow> _dirtyTypes = new();

        private bool _initialized;

        public DeviceTypeViewModel(IRepositoryBase<DeviceType> repository, IDialogService dialogService)
        {
            _repository = repository;
            _dialogService = dialogService;

            LoadedCommand = new DelegateCommand(() => _ = InitializeAsync());
            SearchCommand = new AsyncDelegateCommand(async () =>
            {
                _filter = BuildFilter();
                await PagedDeviceTypes.ReloadAsync(1);
            });
            ResetQueryCommand = new DelegateCommand(() =>
            {
                NameKeyword = string.Empty;
                _filter = _ => true;
                _ = PagedDeviceTypes.ReloadAsync(1);
            });
            AddCommand = new DelegateCommand(() => ShowEditDialog(new DeviceTypeRow(), isNew: true, isEdit: false));
            EditCommand = new DelegateCommand<DeviceTypeRow>(row =>
            {
                if (row != null)
                    ShowEditDialog(row, isNew: _newTypes.Contains(row), isEdit: true);
            });
            DeleteCommand = new DelegateCommand<DeviceTypeRow>(DeleteCmd);
            BatchDeleteCommand = new DelegateCommand<IList>(BatchDeleteCmd);
            SaveCommand = new AsyncDelegateCommand(SaveAsync);
            RefreshCommand = new AsyncDelegateCommand(() => PagedDeviceTypes.RefreshAsync());
            ExportCommand = new AsyncDelegateCommand(ExportAsync);
            ImportCommand = new AsyncDelegateCommand(ImportAsync);
        }

        #region 状态

        public PagedListViewModel<DeviceTypeRow> PagedDeviceTypes { get; } = new();

        public ObservableCollection<DeviceTypeRow> DeviceTypes => PagedDeviceTypes.Items;

        public DeviceTypeRow? SelectedDeviceType { get; set; }

        /// <summary>按类型名称模糊查询</summary>
        public string NameKeyword { get; set; } = string.Empty;

        public SnackbarMessageQueue MessageQueue { get; } = new(TimeSpan.FromSeconds(1.5));

        public DateTime? LastSavedTime { get; private set; }

        [DependsOn(nameof(LastSavedTime))]
        public string LastSavedText => LastSavedTime is { } saved
            ? $"最后保存 {saved:HH:mm:ss}"
            : "尚未保存";

        /// <summary>未保存项数（新增 + 修改）</summary>
        public int UnsavedCount { get; private set; }

        [DependsOn(nameof(UnsavedCount))]
        public bool HasUnsaved => UnsavedCount > 0;

        [DependsOn(nameof(UnsavedCount))]
        public string UnsavedText => $"{UnsavedCount} 项未保存";

        #endregion 状态

        #region 命令

        public DelegateCommand LoadedCommand { get; }
        public AsyncDelegateCommand SearchCommand { get; }
        public DelegateCommand ResetQueryCommand { get; }
        public DelegateCommand AddCommand { get; }
        public DelegateCommand<DeviceTypeRow> EditCommand { get; }
        public DelegateCommand<DeviceTypeRow> DeleteCommand { get; }
        public DelegateCommand<IList> BatchDeleteCommand { get; }
        public AsyncDelegateCommand SaveCommand { get; }
        public AsyncDelegateCommand RefreshCommand { get; }
        public AsyncDelegateCommand ExportCommand { get; }
        public AsyncDelegateCommand ImportCommand { get; }

        #endregion 命令

        #region 加载与分页

        private async Task InitializeAsync()
        {
            if (_initialized)
                return;

            try
            {
                await SeedIfEmptyAsync();
                PagedDeviceTypes.SetPageLoader(LoadPageAsync);
                _initialized = true;
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"加载设备类型失败：{ex.Message}");
            }
        }

        private async Task<PageResult<DeviceTypeRow>> LoadPageAsync(int pageIndex, int pageSize)
        {
            var (items, totalCount) = await _repository.GetPageAsync(
                _filter,
                pageIndex,
                pageSize,
                query => query.OrderByDescending(t => t.CreateTime).ThenBy(t => t.Id));

            var rows = items.Select(e => new DeviceTypeRow(e)).ToList();
            return new PageResult<DeviceTypeRow>(rows, totalCount);
        }

        private async Task SeedIfEmptyAsync()
        {
            if (await _repository.CountAsync(_ => true) > 0)
                return;

            var now = DateTime.Now;
            var seeds = DefaultTypes.Select(t => new DeviceType
            {
                Name = t.Name,
                Code = t.Code,
                Description = t.Description,
                CreateTime = now,
                UpdateTime = now,
            }).ToList();

            await _repository.AddRangeAsync(seeds);
        }

        private Expression<Func<DeviceType, bool>> BuildFilter()
        {
            var name = NameKeyword?.Trim() ?? string.Empty;

            return t => name == "" || t.Name.Contains(name);
        }

        #endregion 加载与分页

        #region 增删改

        /// <summary>
        /// 打开添加 / 编辑弹窗：弹窗只把结果写回这一行，点「保存」才真正入库。
        /// </summary>
        private void ShowEditDialog(DeviceTypeRow row, bool isNew, bool isEdit)
        {
            // 查重范围：数据库里的全部类型 + 界面上尚未保存的新增行（排除自己）
            var existing = _repository.GetList(_ => true)
                .Select(e => new DeviceTypeRow(e))
                .Concat(_newTypes)
                .Where(t => !ReferenceEquals(t, row) && t.Id != row.Id)
                .GroupBy(t => t.Id)
                .Select(g => g.First())
                .ToList();

            var parameters = new DialogParameters
            {
                { "deviceType", row },
                { "isEdit", isEdit },
                { "existingTypes", existing },
            };

            _dialogService.ShowDialog("DeviceTypeEditDialog", parameters, result =>
            {
                if (result.Result != ButtonResult.OK)
                    return;

                if (isNew && !isEdit)
                {
                    _newTypes.Add(row);
                    // 数据库分页下未保存的行不在查询结果里，用待保存行显示在当前页最前面
                    PagedDeviceTypes.AddPending(row);
                    SelectedDeviceType = row;
                }

                _dirtyTypes.Add(row);
                UnsavedCount = _dirtyTypes.Count;
                MessageQueue.Enqueue(isEdit
                    ? "设备类型已修改，保存后写入数据库"
                    : "设备类型已新增，保存后写入数据库");
            });
        }

        private void DeleteCmd(DeviceTypeRow? row)
        {
            if (row == null)
                return;

            var isPending = _newTypes.Remove(row);
            _dirtyTypes.Remove(row);

            try
            {
                if (isPending)
                {
                    // 未保存的新增行只存在于界面，直接移除
                    PagedDeviceTypes.RemovePending(row);
                }
                else
                {
                    _repository.Delete(row.Entity);
                    _ = PagedDeviceTypes.RefreshAsync();
                }

                if (ReferenceEquals(SelectedDeviceType, row))
                    SelectedDeviceType = null;

                UnsavedCount = _dirtyTypes.Count;
                MessageQueue.Enqueue($"已删除设备类型「{row.Name}」");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"删除失败：{ex.Message}");
            }
        }

        private void BatchDeleteCmd(IList? selected)
        {
            var rows = selected?.OfType<DeviceTypeRow>().ToList();
            if (rows == null || rows.Count == 0)
                return;

            var pending = new List<DeviceTypeRow>();
            var persisted = new List<DeviceTypeRow>();
            foreach (var row in rows)
            {
                if (_newTypes.Remove(row))
                    pending.Add(row);
                else
                    persisted.Add(row);

                _dirtyTypes.Remove(row);
            }

            try
            {
                foreach (var row in pending)
                    PagedDeviceTypes.RemovePending(row);

                if (persisted.Count > 0)
                {
                    _repository.DeleteRange(persisted.Select(r => r.Entity).ToList());
                    _ = PagedDeviceTypes.RefreshAsync();
                }

                SelectedDeviceType = null;
                UnsavedCount = _dirtyTypes.Count;
                MessageQueue.Enqueue($"已删除 {rows.Count} 个设备类型");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"批量删除失败：{ex.Message}");
            }
        }

        /// <summary>
        /// 工具栏保存：把界面上新增 / 修改的行统一提交数据库，然后回到第一页刷新。
        /// </summary>
        private async Task SaveAsync()
        {
            if (_dirtyTypes.Count == 0)
            {
                MessageQueue.Enqueue("没有需要保存的更改");
                return;
            }

            var invalid = _dirtyTypes.FirstOrDefault(t =>
                string.IsNullOrWhiteSpace(t.Name) || string.IsNullOrWhiteSpace(t.Code));
            if (invalid != null)
            {
                MessageQueue.Enqueue("存在未填写完整的设备类型，请先编辑补全");
                return;
            }

            var addedRows = _newTypes.ToList();
            var updatedRows = _dirtyTypes.Where(t => !_newTypes.Contains(t)).ToList();
            var now = DateTime.Now;

            try
            {
                foreach (var row in addedRows)
                {
                    row.UpdateTime = now;
                    row.Entity.CreateTime = now;
                    row.ApplyToEntity();
                }

                foreach (var row in updatedRows)
                {
                    row.UpdateTime = now;
                    row.ApplyToEntity();
                }

                if (addedRows.Count > 0)
                    await _repository.AddRangeAsync(addedRows.Select(r => r.Entity).ToList());

                if (updatedRows.Count > 0)
                    _repository.UpdateRange(updatedRows.Select(r => r.Entity).ToList());

                _newTypes.Clear();
                _dirtyTypes.Clear();
                UnsavedCount = 0;
                LastSavedTime = now;

                PagedDeviceTypes.ClearPending();
                await PagedDeviceTypes.ReloadAsync(1);

                MessageQueue.Enqueue((addedRows.Count, updatedRows.Count) switch
                {
                    ( > 0, > 0) => $"保存成功：新增 {addedRows.Count}，更新 {updatedRows.Count}",
                    ( > 0, 0) => $"保存成功：新增 {addedRows.Count}",
                    (0, > 0) => $"保存成功：更新 {updatedRows.Count}",
                    _ => "保存成功",
                });
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"保存失败：{ex.Message}");
            }
        }

        #endregion 增删改

        #region 导入导出

        private async Task ExportAsync()
        {
            var dialog = new SaveFileDialog
            {
                Title = "导出设备类型",
                FileName = $"设备类型_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                Filter = "CSV 文件 (*.csv)|*.csv",
            };
            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var rows = await _repository.GetListAsync(_filter);
                var builder = new StringBuilder();
                builder.AppendLine("类型名称,类型编码,描述,更新时间");
                foreach (var row in rows.OrderByDescending(t => t.CreateTime))
                {
                    builder.AppendLine(string.Join(",",
                        Csv(row.Name),
                        Csv(row.Code),
                        Csv(row.Description),
                        Csv(row.UpdateTime?.ToString("yyyy-MM-dd HH:mm") ?? string.Empty)));
                }

                await File.WriteAllTextAsync(dialog.FileName, builder.ToString(), new UTF8Encoding(true));
                MessageQueue.Enqueue($"已导出 {rows.Count()} 个设备类型");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"导出失败：{ex.Message}");
            }
        }

        private async Task ImportAsync()
        {
            var dialog = new OpenFileDialog
            {
                Title = "导入设备类型",
                Filter = "CSV 文件 (*.csv)|*.csv|所有文件 (*.*)|*.*",
            };
            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var lines = await File.ReadAllLinesAsync(dialog.FileName);
                var added = 0;
                var updated = 0;
                var skipped = 0;

                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var cells = ParseCsvLine(line);
                    if (cells.Count < 2)
                    {
                        skipped++;
                        continue;
                    }

                    var name = cells[0].Trim();
                    var code = cells[1].Trim().ToLowerInvariant();
                    var description = cells.Count > 2 ? cells[2].Trim() : string.Empty;

                    // 表头行
                    if (code is "类型编码" or "code")
                        continue;

                    if (name.Length == 0 || name.Length > 50
                        || code.Length == 0 || code.Length > 32
                        || !code.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_')
                        || description.Length > 255)
                    {
                        skipped++;
                        continue;
                    }

                    var existing = await _repository.FirstOrDefaultAsync(t => t.Code == code);
                    if (existing == null)
                    {
                        await _repository.AddAsync(new DeviceType
                        {
                            Name = name,
                            Code = code,
                            Description = description,
                            CreateTime = DateTime.Now,
                            UpdateTime = DateTime.Now,
                        });
                        added++;
                    }
                    else
                    {
                        existing.Name = name;
                        existing.Description = description;
                        existing.UpdateTime = DateTime.Now;
                        _repository.Update(existing);
                        updated++;
                    }
                }

                await PagedDeviceTypes.ReloadAsync(1);
                MessageQueue.Enqueue($"导入完成：新增 {added}，更新 {updated}，跳过 {skipped}");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"导入失败：{ex.Message}");
            }
        }

        private static string Csv(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";

        /// <summary>解析一行 CSV，支持双引号包裹与逗号、转义双引号</summary>
        private static List<string> ParseCsvLine(string line)
        {
            var cells = new List<string>();
            var builder = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < line.Length; i++)
            {
                var ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            builder.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        builder.Append(ch);
                    }
                }
                else if (ch == '"')
                {
                    inQuotes = true;
                }
                else if (ch == ',')
                {
                    cells.Add(builder.ToString());
                    builder.Clear();
                }
                else
                {
                    builder.Append(ch);
                }
            }

            cells.Add(builder.ToString());
            return cells;
        }

        #endregion 导入导出
    }
}
