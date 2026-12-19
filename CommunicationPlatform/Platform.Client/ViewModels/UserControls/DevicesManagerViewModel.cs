using System.Collections.ObjectModel;
using System.Linq.Expressions;
using MaterialDesignThemes.Wpf;
using Platform.Client.Models.Entity;
using Platform.Model.Model;
using Platform.Model.Query;
using Platform.Model.Repository;
using Platform.Shared.Util;
using Platform.Wpf;
using PropertyChanged;

namespace Platform.Client.ViewModels.UserControls
{
    [AddINotifyPropertyChangedInterface]
    internal class DevicesManagerViewModel : BindableBase
    {
        /// <summary>
        /// 通用分页状态：当前页数据、页码、每页条数与翻页命令
        /// </summary>
        public PagedListViewModel<DeviceRow> PagedDevices { get; } = new();

        /// <summary>
        /// 当前页设备（行模型实现属性通知，编辑后表格即时刷新）
        /// </summary>
        public ObservableCollection<DeviceRow> Devices => PagedDevices.Items;

        public DeviceRow? SelectedDevice { get; set; }
        public DeviceQuery DeviceQuery { get; set; } = new DeviceQuery();
        public ObservableCollection<EnumItem> values { get; set; } = new DeviceQuery().ProtocolItems;
        public bool SelectAll { get; set; }
        public SnackbarMessageQueue MessageQueue { get; } = new SnackbarMessageQueue(TimeSpan.FromSeconds(1.5));

        public DateTime? LastSavedTime { get; private set; }

        [DependsOn(nameof(LastSavedTime))]
        public string LastSavedText => LastSavedTime is { } saved
            ? $"最后保存 {saved:HH:mm:ss}"
            : "尚未保存";

        /// <summary>状态栏：未保存项数</summary>
        public int UnsavedCount { get; private set; }

        [DependsOn(nameof(UnsavedCount))]
        public bool HasUnsaved => UnsavedCount > 0;

        [DependsOn(nameof(UnsavedCount))]
        public string UnsavedText => $"{UnsavedCount} 项未保存";

        public DelegateCommand ResetQueryCommand { get; }
        public AsyncDelegateCommand<DeviceQuery> SearchCommand { get; }
        public DelegateCommand<DeviceRow> DeleteCommand { get; }
        public DelegateCommand<DeviceRow> EditCommand { get; }
        public DelegateCommand<DeviceRow> ViewCommand { get; }
        public DelegateCommand<DeviceRow> TestCommand { get; }
        public DelegateCommand<System.Collections.IList> BatchDeleteCommand { get; }
        public AsyncDelegateCommand SaveCommand { get; }
        public DelegateCommand ImportCommand { get; }
        public DelegateCommand AddCommand { get; }
        public DelegateCommand LoadedCommand { get; }

        private readonly IDialogService _dialogService;
        private readonly IRepositoryBase<Device> _repository;

        // 当前生效的查询条件快照：只在首次加载/点击查询时更新，翻页沿用， 避免用户改了筛选框但没点查询就翻页导致数据“半路变化”
        private Expression<Func<Device , bool>> _pageFilter = default!;

        // 新增未保存的行，保存时走新增，删除时不必提交仓储
        private readonly HashSet<DeviceRow> _newDevices = [];

        // 已修改但未保存的设备（含翻页后不在当前页的），按对象引用去重，保存时统一提交
        private readonly HashSet<DeviceRow> _dirtyDevices = [];

        public DevicesManagerViewModel(IRepositoryBase<Device> repository , IDialogService dialogService)
        {
            _repository = repository;
            _dialogService = dialogService;
            ResetQueryCommand = new DelegateCommand(() => { DeviceQuery = new DeviceQuery(); });
            SearchCommand = new AsyncDelegateCommand<DeviceQuery>(SearchCmd);
            DeleteCommand = new DelegateCommand<DeviceRow>(DeleteCmd);
            EditCommand = new DelegateCommand<DeviceRow>(EditCmd);
            ViewCommand = new DelegateCommand<DeviceRow>(ViewCmd);
            TestCommand = new DelegateCommand<DeviceRow>(TestCmd);
            BatchDeleteCommand = new DelegateCommand<System.Collections.IList>(BatchDeleteCmd);
            SaveCommand = new AsyncDelegateCommand(SaveCmd);
            ImportCommand = new DelegateCommand(ImportCmd);
            LoadedCommand = new DelegateCommand(LoadedCmd);
            AddCommand = new DelegateCommand(AddCmd);
        }

        private void AddCmd()
        {
            var row = new DeviceRow();
            ShowDeviceDialog(row , isNew: true);
        }

        // 新增 / 编辑共用：弹窗确认后才写入内存并标记待保存，统一由「保存」提交数据库
        private void ShowDeviceDialog(DeviceRow row , bool isNew)
        {
            var parameters = new DialogParameters
            {
                { "device", row },
                { "isNew", isNew },
            };
            _dialogService.ShowDialog("DeviceEditDialog" , parameters , result =>
            {
                if (result.Result != ButtonResult.OK)
                    return;

                if (isNew)
                {
                    _ = _newDevices.Add(row);
                    _ = _dirtyDevices.Add(row);
                    // 数据库分页下未保存的行不在查询结果里，用待保存行显示在当前页最前面
                    PagedDevices.AddPending(row);
                    SelectedDevice = row;
                }
                else
                {
                    if (!_newDevices.Contains(row))
                        _ = _dirtyDevices.Add(row);
                }

                UnsavedCount = _dirtyDevices.Count;
                MessageQueue.Enqueue(isNew ? "设备已新增，保存后写入数据库" : "设备已修改，保存后写入数据库");
            });
        }

        private void LoadedCmd()
        {
            _pageFilter = DeviceQuery.ToExpression();
            PagedDevices.SetPageLoader(LoadPageAsync);
        }

        // 每次翻页/查询都按生效的查询条件向数据库取一页；按创建时间倒序，最新数据在第一页
        private async Task<PageResult<DeviceRow>> LoadPageAsync(int pageIndex , int pageSize)
        {
            var (items , totalCount) = await _repository.GetPageAsync(
                _pageFilter ,
                pageIndex ,
                pageSize ,
                query => query.OrderByDescending(d => d.CreateTime).ThenBy(d => d.Id));

            var rows = items.Select(e => new DeviceRow(e)).ToList();
            return new PageResult<DeviceRow>(rows , totalCount);
        }

        private void ViewCmd(DeviceRow row)
        {
        }

        private void EditCmd(DeviceRow row)
        {
            if (row is null)
                return;
            ShowDeviceDialog(row , isNew: false);
        }

        private void DeleteCmd(DeviceRow row)
        {
            if (row == null)
                return;

            _ = _dirtyDevices.Remove(row);

            if (_newDevices.Remove(row))
            {
                // 未保存的行只存在于界面，直接移除即可
                _ = PagedDevices.RemovePending(row);
            }
            else
            {
                _ = _repository.Delete(row.Entity);
                _ = PagedDevices.RefreshAsync();
            }

            UnsavedCount = _dirtyDevices.Count;

            if (ReferenceEquals(SelectedDevice , row))
                SelectedDevice = null;

            MessageQueue.Enqueue(string.IsNullOrWhiteSpace(row.Name) ? "已删除设备" : $"已删除设备「{row.Name}」");
        }

        private void TestCmd(DeviceRow row)
        {
        }

        private void BatchDeleteCmd(System.Collections.IList? selected)
        {
            var rows = selected?.OfType<DeviceRow>().ToList();
            if (rows == null || rows.Count == 0)
                return;

            foreach (var row in rows)
                _ = _dirtyDevices.Remove(row);

            var unsaved = rows.Where(_newDevices.Remove).ToList();
            foreach (var row in unsaved)
                _ = PagedDevices.RemovePending(row);

            var persisted = rows.Except(unsaved).ToList();
            if (persisted.Count > 0)
            {
                _ = _repository.DeleteRange(persisted.Select(r => r.Entity).ToList());
                _ = PagedDevices.RefreshAsync();
            }

            UnsavedCount = _dirtyDevices.Count;
            SelectedDevice = null;
            MessageQueue.Enqueue($"已删除 {rows.Count} 台设备");
        }

        private async Task SaveCmd()
        {
            if (_dirtyDevices.Count == 0)
            {
                MessageQueue.Enqueue("没有需要保存的修改");
                return;
            }

            // 设备名称必填：拦截未填名称的脏行，避免脏数据入库
            var invalid = _dirtyDevices.FirstOrDefault(d => string.IsNullOrWhiteSpace(d.Name));
            if (invalid != null)
            {
                MessageQueue.Enqueue("存在未填写名称的设备，请先编辑补全再保存");
                return;
            }

            var added = _newDevices.ToList();
            var updated = _dirtyDevices.Where(d => !_newDevices.Contains(d)).ToList();

            var now = DateTime.Now;
            foreach (var row in updated)
            {
                row.Entity.UpdateTime = now;
                row.ApplyToEntity();
            }

            try
            {
                if (added.Count > 0)
                {
                    foreach (var row in added)
                    {
                        row.Entity.CreateTime = now;
                        row.Entity.UpdateTime = now;
                        row.ApplyToEntity();
                    }
                    _ = await _repository.AddRangeAsync(added.Select(r => r.Entity).ToList());
                }
                if (updated.Count > 0)
                    _ = _repository.UpdateRange(updated.Select(r => r.Entity).ToList());

                _newDevices.Clear();
                _dirtyDevices.Clear();
                UnsavedCount = 0;
                LastSavedTime = DateTime.Now;
                PagedDevices.ClearPending();
                await PagedDevices.RefreshAsync();

                MessageQueue.Enqueue((added.Count , updated.Count) switch
                {
                    ( > 0, > 0) => $"保存成功：新增 {added.Count} 台，更新 {updated.Count} 台",
                    ( > 0, 0) => $"保存成功：新增 {added.Count} 台",
                    (0, > 0) => $"保存成功：更新 {updated.Count} 台",
                    _ => "保存成功"
                });
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"保存失败：{ex.Message}");
            }
        }

        // TODO: 待接入文件导入逻辑
        private void ImportCmd()
        {
        }

        private async Task SearchCmd(DeviceQuery query)
        {
            // 点击查询时冻结筛选条件，后续翻页沿用它；查询后回到第一页
            DeviceQuery = query;
            _pageFilter = query.ToExpression();
            await PagedDevices.ReloadAsync(1);
        }
    }
}