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
    /// 信号分组页：分页列表 + 查询/重置 + 添加/编辑（弹窗只写回行）+ 删除/批量删除 + 导入/导出。
    /// 与设备类型页一致：新增、修改先留在界面上，由工具栏「保存」统一提交数据库；删除立即写库。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    internal class SignalGroupViewModel : BindableBase
    {
        private static readonly (string Name, string Code, string Description)[] DefaultGroups =
        {
            ("运行状态", "run_status", "启停、运行、故障等开关量"),
            ("温度", "temperature", "温度类模拟量"),
            ("压力", "pressure", "压力类模拟量"),
            ("流量", "flow", "流量类模拟量"),
            ("电气参数", "electrical", "电压、电流、功率等电气量"),
            ("报警", "alarm", "报警与联锁信号"),
        };

        private readonly IRepositoryBase<SignalGroup> _repository;
        private readonly IDialogService _dialogService;

        // 当前生效的查询条件快照：点击查询时更新，翻页沿用
        private Expression<Func<SignalGroup, bool>> _filter = _ => true;

        // 新增但尚未入库的行
        private readonly HashSet<SignalGroupRow> _newGroups = new();

        // 已修改（含新增）尚未保存的行
        private readonly HashSet<SignalGroupRow> _dirtyGroups = new();

        private bool _initialized;

        public SignalGroupViewModel(IRepositoryBase<SignalGroup> repository, IDialogService dialogService)
        {
            _repository = repository;
            _dialogService = dialogService;

            LoadedCommand = new DelegateCommand(() => _ = InitializeAsync());
            SearchCommand = new AsyncDelegateCommand(async () =>
            {
                _filter = BuildFilter();
                await PagedSignalGroups.ReloadAsync(1);
            });
            ResetQueryCommand = new DelegateCommand(() =>
            {
                NameKeyword = string.Empty;
                _filter = _ => true;
                _ = PagedSignalGroups.ReloadAsync(1);
            });
            AddCommand = new DelegateCommand(() => ShowEditDialog(new SignalGroupRow(), isNew: true, isEdit: false));
            EditCommand = new DelegateCommand<SignalGroupRow>(row =>
            {
                if (row != null)
                    ShowEditDialog(row, isNew: _newGroups.Contains(row), isEdit: true);
            });
            DeleteCommand = new DelegateCommand<SignalGroupRow>(DeleteCmd);
            BatchDeleteCommand = new DelegateCommand<IList>(BatchDeleteCmd);
            SaveCommand = new AsyncDelegateCommand(SaveAsync);
            RefreshCommand = new AsyncDelegateCommand(() => PagedSignalGroups.RefreshAsync());
            ExportCommand = new AsyncDelegateCommand(ExportAsync);
            ImportCommand = new AsyncDelegateCommand(ImportAsync);
        }

        #region 状态

        public PagedListViewModel<SignalGroupRow> PagedSignalGroups { get; } = new();

        public ObservableCollection<SignalGroupRow> SignalGroups => PagedSignalGroups.Items;

        public SignalGroupRow? SelectedSignalGroup { get; set; }

        /// <summary>按分组名称模糊查询</summary>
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
        public DelegateCommand<SignalGroupRow> EditCommand { get; }
        public DelegateCommand<SignalGroupRow> DeleteCommand { get; }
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
                PagedSignalGroups.SetPageLoader(LoadPageAsync);
                _initialized = true;
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"加载信号分组失败：{ex.Message}");
            }
        }

        private async Task<PageResult<SignalGroupRow>> LoadPageAsync(int pageIndex, int pageSize)
        {
            var (items, totalCount) = await _repository.GetPageAsync(
                _filter,
                pageIndex,
                pageSize,
                query => query.OrderByDescending(g => g.CreateTime).ThenBy(g => g.Id));

            var rows = items.Select(e => new SignalGroupRow(e)).ToList();
            return new PageResult<SignalGroupRow>(rows, totalCount);
        }

        private async Task SeedIfEmptyAsync()
        {
            await EnsureSeededAsync(_repository);
        }

        /// <summary>
        /// 空表时写入一份常用分组，供本页与信号编辑弹窗的分组下拉共用。
        /// </summary>
        internal static async Task EnsureSeededAsync(IRepositoryBase<SignalGroup> repository)
        {
            if (await repository.CountAsync(_ => true) > 0)
                return;

            var now = DateTime.Now;
            var seeds = DefaultGroups.Select(g => new SignalGroup
            {
                Name = g.Name,
                Code = g.Code,
                Description = g.Description,
                CreateTime = now,
                UpdateTime = now,
            }).ToList();

            await repository.AddRangeAsync(seeds);
        }

        private Expression<Func<SignalGroup, bool>> BuildFilter()
        {
            var name = NameKeyword?.Trim() ?? string.Empty;

            return g => name == "" || g.Name.Contains(name);
        }

        #endregion 加载与分页

        #region 增删改

        /// <summary>
        /// 打开添加 / 编辑弹窗：弹窗只把结果写回这一行，点「保存」才真正入库。
        /// </summary>
        private void ShowEditDialog(SignalGroupRow row, bool isNew, bool isEdit)
        {
            // 查重范围：数据库里的全部分组 + 界面上尚未保存的新增行（排除自己）
            var existing = _repository.GetList(_ => true)
                .Select(e => new SignalGroupRow(e))
                .Concat(_newGroups)
                .Where(g => !ReferenceEquals(g, row) && g.Id != row.Id)
                .GroupBy(g => g.Id)
                .Select(g => g.First())
                .ToList();

            var parameters = new DialogParameters
            {
                { "signalGroup", row },
                { "isEdit", isEdit },
                { "existingGroups", existing },
            };

            _dialogService.ShowDialog("SignalGroupEditDialog", parameters, result =>
            {
                if (result.Result != ButtonResult.OK)
                    return;

                if (isNew && !isEdit)
                {
                    _newGroups.Add(row);
                    // 数据库分页下未保存的行不在查询结果里，用待保存行显示在当前页最前面
                    PagedSignalGroups.AddPending(row);
                    SelectedSignalGroup = row;
                }

                _dirtyGroups.Add(row);
                UnsavedCount = _dirtyGroups.Count;
                MessageQueue.Enqueue(isEdit
                    ? "信号分组已修改，保存后写入数据库"
                    : "信号分组已新增，保存后写入数据库");
            });
        }

        private void DeleteCmd(SignalGroupRow? row)
        {
            if (row == null)
                return;

            var isPending = _newGroups.Remove(row);
            _dirtyGroups.Remove(row);

            try
            {
                if (isPending)
                {
                    // 未保存的新增行只存在于界面，直接移除
                    PagedSignalGroups.RemovePending(row);
                }
                else
                {
                    _repository.Delete(row.Entity);
                    _ = PagedSignalGroups.RefreshAsync();
                }

                if (ReferenceEquals(SelectedSignalGroup, row))
                    SelectedSignalGroup = null;

                UnsavedCount = _dirtyGroups.Count;
                MessageQueue.Enqueue($"已删除信号分组「{row.Name}」");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"删除失败：{ex.Message}");
            }
        }

        private void BatchDeleteCmd(IList? selected)
        {
            var rows = selected?.OfType<SignalGroupRow>().ToList();
            if (rows == null || rows.Count == 0)
                return;

            var pending = new List<SignalGroupRow>();
            var persisted = new List<SignalGroupRow>();
            foreach (var row in rows)
            {
                if (_newGroups.Remove(row))
                    pending.Add(row);
                else
                    persisted.Add(row);

                _dirtyGroups.Remove(row);
            }

            try
            {
                foreach (var row in pending)
                    PagedSignalGroups.RemovePending(row);

                if (persisted.Count > 0)
                {
                    _repository.DeleteRange(persisted.Select(r => r.Entity).ToList());
                    _ = PagedSignalGroups.RefreshAsync();
                }

                SelectedSignalGroup = null;
                UnsavedCount = _dirtyGroups.Count;
                MessageQueue.Enqueue($"已删除 {rows.Count} 个信号分组");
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
            if (_dirtyGroups.Count == 0)
            {
                MessageQueue.Enqueue("没有需要保存的更改");
                return;
            }

            var invalid = _dirtyGroups.FirstOrDefault(g =>
                string.IsNullOrWhiteSpace(g.Name) || string.IsNullOrWhiteSpace(g.Code));
            if (invalid != null)
            {
                MessageQueue.Enqueue("存在未填写完整的信号分组，请先编辑补全");
                return;
            }

            var addedRows = _newGroups.ToList();
            var updatedRows = _dirtyGroups.Where(g => !_newGroups.Contains(g)).ToList();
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

                _newGroups.Clear();
                _dirtyGroups.Clear();
                UnsavedCount = 0;
                LastSavedTime = now;

                PagedSignalGroups.ClearPending();
                await PagedSignalGroups.ReloadAsync(1);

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
                Title = "导出信号分组",
                FileName = $"信号分组_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                Filter = "CSV 文件 (*.csv)|*.csv",
            };
            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var rows = await _repository.GetListAsync(_filter);
                var builder = new StringBuilder();
                builder.AppendLine("分组名称,分组编码,描述,更新时间");
                foreach (var row in rows.OrderByDescending(g => g.CreateTime))
                {
                    builder.AppendLine(string.Join(",",
                        Csv(row.Name),
                        Csv(row.Code),
                        Csv(row.Description),
                        Csv(row.UpdateTime?.ToString("yyyy-MM-dd HH:mm") ?? string.Empty)));
                }

                await File.WriteAllTextAsync(dialog.FileName, builder.ToString(), new UTF8Encoding(true));
                MessageQueue.Enqueue($"已导出 {rows.Count()} 个信号分组");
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
                Title = "导入信号分组",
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
                    if (code is "分组编码" or "code")
                        continue;

                    if (name.Length == 0 || name.Length > 50
                        || code.Length == 0 || code.Length > 32
                        || !code.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_')
                        || description.Length > 255)
                    {
                        skipped++;
                        continue;
                    }

                    var existing = await _repository.FirstOrDefaultAsync(g => g.Code == code);
                    if (existing == null)
                    {
                        await _repository.AddAsync(new SignalGroup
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

                await PagedSignalGroups.ReloadAsync(1);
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
