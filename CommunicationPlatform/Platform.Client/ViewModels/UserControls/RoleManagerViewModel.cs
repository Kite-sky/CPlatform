using MaterialDesignThemes.Wpf;
using Platform.Client.Models.Entity;
using Platform.Client.Services;
using Platform.Model.Model;
using Platform.Model.Repository;
using Platform.Wpf;
using PropertyChanged;
using System.Collections;
using System.Collections.ObjectModel;
using System.Linq.Expressions;

namespace Platform.Client.ViewModels.UserControls
{
    /// <summary>
    /// 角色管理页：角色表格 + 查询 + 增删改 + 每行「编辑权限」入口 + 底部未保存栏。
    /// 新增 / 修改 / 权限变更先留在界面，由工具栏「保存」统一提交；删除立即写库。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    internal class RoleManagerViewModel : BindableBase
    {
        private readonly IRepositoryBase<Role> _repository;
        private readonly IRepositoryBase<User> _userRepository;
        private readonly IDialogService _dialogService;

        private Expression<Func<Role, bool>> _filter = _ => true;

        private readonly HashSet<RoleRow> _newRoles = new();
        private readonly HashSet<RoleRow> _dirtyRoles = new();

        private Dictionary<Guid, int> _userCounts = new();
        private bool _initialized;

        public RoleManagerViewModel(IRepositoryBase<Role> repository, IRepositoryBase<User> userRepository, IDialogService dialogService)
        {
            _repository = repository;
            _userRepository = userRepository;
            _dialogService = dialogService;

            LoadedCommand = new DelegateCommand(() => _ = InitializeAsync());
            SearchCommand = new AsyncDelegateCommand(async () =>
            {
                _filter = BuildFilter();
                await PagedRoles.ReloadAsync(1);
            });
            ResetQueryCommand = new DelegateCommand(() =>
            {
                NameKeyword = string.Empty;
                EnabledFilter = null;
                _filter = _ => true;
                _ = PagedRoles.ReloadAsync(1);
            });
            AddCommand = new DelegateCommand(() => ShowEditDialog(new RoleRow(), isNew: true, isEdit: false));
            EditCommand = new DelegateCommand<RoleRow>(row =>
            {
                if (row != null)
                    ShowEditDialog(row, isNew: _newRoles.Contains(row), isEdit: true);
            });
            EditPermissionCommand = new DelegateCommand<RoleRow>(ShowPermissionDialog);
            DeleteCommand = new DelegateCommand<RoleRow>(DeleteCmd);
            BatchDeleteCommand = new DelegateCommand<IList>(BatchDeleteCmd);
            SaveCommand = new AsyncDelegateCommand(SaveAsync);
            RefreshCommand = new AsyncDelegateCommand(() => PagedRoles.RefreshAsync());
        }

        #region 状态

        public PagedListViewModel<RoleRow> PagedRoles { get; } = new();

        public ObservableCollection<RoleRow> Roles => PagedRoles.Items;

        public RoleRow? SelectedRole { get; set; }

        public string NameKeyword { get; set; } = string.Empty;

        /// <summary>状态查询选项</summary>
        public List<FilterOption> StatusOptions { get; } = new()
        {
            new() { Label = "全部", Value = null },
            new() { Label = "启用", Value = true },
            new() { Label = "停用", Value = false },
        };

        /// <summary>状态查询：null=全部，true=启用，false=停用</summary>
        public bool? EnabledFilter { get; set; }

        public SnackbarMessageQueue MessageQueue { get; } = new(TimeSpan.FromSeconds(1.5));

        public DateTime? LastSavedTime { get; private set; }

        [DependsOn(nameof(LastSavedTime))]
        public string LastSavedText => LastSavedTime is { } saved
            ? $"最后保存 {saved:HH:mm:ss}"
            : "尚未保存";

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
        public DelegateCommand<RoleRow> EditCommand { get; }
        public DelegateCommand<RoleRow> EditPermissionCommand { get; }
        public DelegateCommand<RoleRow> DeleteCommand { get; }
        public DelegateCommand<IList> BatchDeleteCommand { get; }
        public AsyncDelegateCommand SaveCommand { get; }
        public AsyncDelegateCommand RefreshCommand { get; }

        #endregion 命令

        #region 加载与分页

        private async Task InitializeAsync()
        {
            if (_initialized)
                return;

            try
            {
                await RefreshUserCountsAsync();
                PagedRoles.SetPageLoader(LoadPageAsync);
                _initialized = true;
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"加载角色失败：{ex.Message}");
            }
        }

        private async Task RefreshUserCountsAsync()
        {
            var users = await _userRepository.GetListAsync(_ => true);
            _userCounts = users.GroupBy(u => u.RoleId).ToDictionary(g => g.Key, g => g.Count());
        }

        private async Task<PageResult<RoleRow>> LoadPageAsync(int pageIndex, int pageSize)
        {
            // 翻页前刷新一次用户数，保证删除用户后角色列表计数同步
            await RefreshUserCountsAsync();

            var (items, totalCount) = await _repository.GetPageAsync(
                _filter,
                pageIndex,
                pageSize,
                query => query.OrderByDescending(r => r.CreateTime).ThenBy(r => r.Id));

            var rows = items.Select(e =>
            {
                var row = new RoleRow(e);
                row.UserCount = _userCounts.TryGetValue(e.Id, out var c) ? c : 0;
                return row;
            }).ToList();
            return new PageResult<RoleRow>(rows, totalCount);
        }

        private Expression<Func<Role, bool>> BuildFilter()
        {
            var keyword = NameKeyword?.Trim() ?? string.Empty;
            var enabled = EnabledFilter;

            return r =>
                (keyword == "" || (r.Name != null && r.Name.Contains(keyword)))
                && (enabled == null || r.IsEnabled == enabled.Value);
        }

        #endregion 加载与分页

        #region 增删改

        private void ShowEditDialog(RoleRow row, bool isNew, bool isEdit)
        {
            var existing = _repository.GetList(_ => true)
                .Select(e => new RoleRow(e))
                .Concat(_newRoles)
                .Where(r => !ReferenceEquals(r, row) && r.Id != row.Id)
                .GroupBy(r => r.Id)
                .Select(g => g.First())
                .ToList();

            var parameters = new DialogParameters
            {
                { "role", row },
                { "isEdit", isEdit },
                { "existingRoles", existing },
            };

            _dialogService.ShowDialog("RoleEditDialog", parameters, result =>
            {
                if (result.Result != ButtonResult.OK)
                    return;

                if (isNew && !isEdit)
                {
                    _newRoles.Add(row);
                    PagedRoles.AddPending(row);
                    SelectedRole = row;
                }

                _dirtyRoles.Add(row);
                UnsavedCount = _dirtyRoles.Count;
                MessageQueue.Enqueue(isEdit ? "角色已修改，保存后写入数据库" : "角色已新增，保存后写入数据库");
            });
        }

        private void ShowPermissionDialog(RoleRow? row)
        {
            if (row is null)
                return;

            var parameters = new DialogParameters { { "role", row } };
            _dialogService.ShowDialog("PermissionEditDialog", parameters, result =>
            {
                if (result.Result != ButtonResult.OK)
                    return;

                _dirtyRoles.Add(row);
                UnsavedCount = _dirtyRoles.Count;
                MessageQueue.Enqueue($"「{row.Name}」的权限已更新，保存后写入数据库");
            });
        }

        private void DeleteCmd(RoleRow? row)
        {
            if (row is null)
                return;

            if (!CanDelete(row, out var reason))
            {
                MessageQueue.Enqueue(reason);
                return;
            }

            var isPending = _newRoles.Remove(row);
            _dirtyRoles.Remove(row);

            try
            {
                if (isPending)
                {
                    PagedRoles.RemovePending(row);
                }
                else
                {
                    _repository.Delete(row.Entity);
                    _ = PagedRoles.RefreshAsync();
                }

                if (ReferenceEquals(SelectedRole, row))
                    SelectedRole = null;

                UnsavedCount = _dirtyRoles.Count;
                MessageQueue.Enqueue($"已删除角色「{row.Name}」");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"删除失败：{ex.Message}");
            }
        }

        private void BatchDeleteCmd(IList? selected)
        {
            var rows = selected?.OfType<RoleRow>().ToList();
            if (rows == null || rows.Count == 0)
                return;

            foreach (var row in rows)
            {
                if (!CanDelete(row, out var reason))
                {
                    MessageQueue.Enqueue(reason);
                    return;
                }
            }

            var pending = new List<RoleRow>();
            var persisted = new List<RoleRow>();
            foreach (var row in rows)
            {
                if (_newRoles.Remove(row))
                    pending.Add(row);
                else
                    persisted.Add(row);
                _dirtyRoles.Remove(row);
            }

            try
            {
                foreach (var row in pending)
                    PagedRoles.RemovePending(row);

                if (persisted.Count > 0)
                {
                    _repository.DeleteRange(persisted.Select(r => r.Entity).ToList());
                    _ = PagedRoles.RefreshAsync();
                }

                SelectedRole = null;
                UnsavedCount = _dirtyRoles.Count;
                MessageQueue.Enqueue($"已删除 {rows.Count} 个角色");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"批量删除失败：{ex.Message}");
            }
        }

        private bool CanDelete(RoleRow row, out string reason)
        {
            if (row.IsSystem)
            {
                reason = $"「{row.Name}」是系统预置角色，不可删除";
                return false;
            }
            if (row.UserCount > 0)
            {
                reason = $"「{row.Name}」下仍有 {row.UserCount} 个用户，请先调整这些用户的角色";
                return false;
            }
            reason = string.Empty;
            return true;
        }

        private async Task SaveAsync()
        {
            if (_dirtyRoles.Count == 0)
            {
                MessageQueue.Enqueue("没有需要保存的更改");
                return;
            }

            var invalid = _dirtyRoles.FirstOrDefault(r => string.IsNullOrWhiteSpace(r.Name));
            if (invalid != null)
            {
                MessageQueue.Enqueue("存在未填写完整的角色，请先编辑补全");
                return;
            }

            var dup = _dirtyRoles
                .GroupBy(r => r.Name.Trim(), StringComparer.Ordinal)
                .FirstOrDefault(g => g.Count() > 1);
            if (dup != null)
            {
                MessageQueue.Enqueue($"存在重复角色名称「{dup.Key}」，请修改后保存");
                return;
            }

            var operatorName = string.IsNullOrEmpty(AppSession.UserName) ? "system" : AppSession.UserName;
            var addedRows = _newRoles.ToList();
            var updatedRows = _dirtyRoles.Where(r => !_newRoles.Contains(r)).ToList();
            var now = DateTime.Now;

            try
            {
                foreach (var row in addedRows)
                {
                    row.Entity.CreateTime = now;
                    row.Entity.CreateUser = operatorName;
                    row.ApplyToEntity();
                }

                foreach (var row in updatedRows)
                {
                    row.Entity.UpdateTime = now;
                    row.Entity.UpdateUser = operatorName;
                    row.ApplyToEntity();
                }

                if (addedRows.Count > 0)
                    await _repository.AddRangeAsync(addedRows.Select(r => r.Entity).ToList());

                if (updatedRows.Count > 0)
                    _repository.UpdateRange(updatedRows.Select(r => r.Entity).ToList());

                _newRoles.Clear();
                _dirtyRoles.Clear();
                UnsavedCount = 0;
                LastSavedTime = now;

                PagedRoles.ClearPending();
                await PagedRoles.ReloadAsync(1);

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
    }
}
