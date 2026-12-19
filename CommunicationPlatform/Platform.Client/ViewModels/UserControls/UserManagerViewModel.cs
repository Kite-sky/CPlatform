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
    /// 用户管理页：分页列表 + 查询（账号/角色/状态）+ 增删改批量删 + 重置密码 + 底部未保存栏。
    /// 与信号分组页一致：新增 / 修改先留在界面，由工具栏「保存」统一提交；删除、重置密码立即写库。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    internal class UserManagerViewModel : BindableBase
    {
        private readonly IRepositoryBase<User> _repository;
        private readonly IRepositoryBase<Role> _roleRepository;
        private readonly IDialogService _dialogService;

        private Expression<Func<User, bool>> _filter = _ => true;

        private readonly HashSet<UserRow> _newUsers = new();
        private readonly HashSet<UserRow> _dirtyUsers = new();

        private Dictionary<Guid, string> _roleNames = new();
        private bool _initialized;

        public UserManagerViewModel(IRepositoryBase<User> repository, IRepositoryBase<Role> roleRepository, IDialogService dialogService)
        {
            _repository = repository;
            _roleRepository = roleRepository;
            _dialogService = dialogService;

            LoadedCommand = new DelegateCommand(() => _ = InitializeAsync());
            SearchCommand = new AsyncDelegateCommand(async () =>
            {
                _filter = BuildFilter();
                await PagedUsers.ReloadAsync(1);
            });
            ResetQueryCommand = new DelegateCommand(() =>
            {
                UserNameKeyword = string.Empty;
                SelectedRoleFilter = RolesForFilter.FirstOrDefault();
                EnabledFilter = null;
                _filter = _ => true;
                _ = PagedUsers.ReloadAsync(1);
            });
            AddCommand = new DelegateCommand(() => ShowEditDialog(new UserRow(), isNew: true, isEdit: false));
            EditCommand = new DelegateCommand<UserRow>(row =>
            {
                if (row != null)
                    ShowEditDialog(row, isNew: _newUsers.Contains(row), isEdit: true);
            });
            DeleteCommand = new DelegateCommand<UserRow>(DeleteCmd);
            BatchDeleteCommand = new DelegateCommand<IList>(BatchDeleteCmd);
            ResetPasswordCommand = new DelegateCommand<UserRow>(ResetPasswordCmd);
            SaveCommand = new AsyncDelegateCommand(SaveAsync);
            RefreshCommand = new AsyncDelegateCommand(() => PagedUsers.RefreshAsync());
        }

        #region 状态

        public PagedListViewModel<UserRow> PagedUsers { get; } = new();

        public ObservableCollection<UserRow> Users => PagedUsers.Items;

        public UserRow? SelectedUser { get; set; }

        /// <summary>角色下拉（查询条件 + 编辑弹窗共用，仅真实角色）</summary>
        public ObservableCollection<RoleRow> RolesForPicker { get; } = new();

        /// <summary>角色筛选下拉（含「全部」哨兵，Id = Guid.Empty 表示不过滤）</summary>
        public ObservableCollection<RoleRow> RolesForFilter { get; } = new();

        public string UserNameKeyword { get; set; } = string.Empty;

        public RoleRow? SelectedRoleFilter { get; set; }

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
        public DelegateCommand<UserRow> EditCommand { get; }
        public DelegateCommand<UserRow> DeleteCommand { get; }
        public DelegateCommand<IList> BatchDeleteCommand { get; }
        public DelegateCommand<UserRow> ResetPasswordCommand { get; }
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
                await LoadRolesAsync();
                PagedUsers.SetPageLoader(LoadPageAsync);
                _initialized = true;
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"加载用户失败：{ex.Message}");
            }
        }

        private async Task LoadRolesAsync()
        {
            var roles = (await _roleRepository.GetListAsync(_ => true)).OrderBy(r => r.CreateTime).ToList();
            _roleNames = roles.ToDictionary(r => r.Id, r => r.Name);
            RolesForPicker.Clear();
            foreach (var r in roles)
                RolesForPicker.Add(new RoleRow(r));

            RolesForFilter.Clear();
            RolesForFilter.Add(new RoleRow(new Role { Name = "全部", Icon = "AccountMultiple" }));
            foreach (var r in RolesForPicker)
                RolesForFilter.Add(r);
            SelectedRoleFilter = RolesForFilter.FirstOrDefault();
        }

        private async Task<PageResult<UserRow>> LoadPageAsync(int pageIndex, int pageSize)
        {
            var (items, totalCount) = await _repository.GetPageAsync(
                _filter,
                pageIndex,
                pageSize,
                query => query.OrderByDescending(u => u.CreateTime).ThenBy(u => u.Id));

            var rows = items.Select(e =>
            {
                var row = new UserRow(e);
                if (string.IsNullOrEmpty(row.RoleName) && _roleNames.TryGetValue(e.RoleId, out var rn))
                    row.RoleName = rn;
                return row;
            }).ToList();
            return new PageResult<UserRow>(rows, totalCount);
        }

        private Expression<Func<User, bool>> BuildFilter()
        {
            var keyword = UserNameKeyword?.Trim() ?? string.Empty;
            var roleId = SelectedRoleFilter?.Id;
            var enabled = EnabledFilter;

            return u =>
                (keyword == "" || (u.UserName != null && u.UserName.Contains(keyword))
                              || (u.DisplayName != null && u.DisplayName.Contains(keyword)))
                && (roleId == null || roleId == Guid.Empty || u.RoleId == roleId.Value)
                && (enabled == null || u.IsEnabled == enabled.Value);
        }

        #endregion 加载与分页

        #region 增删改

        private void ShowEditDialog(UserRow row, bool isNew, bool isEdit)
        {
            var existing = _repository.GetList(_ => true)
                .Select(e => new UserRow(e))
                .Concat(_newUsers)
                .Where(u => !ReferenceEquals(u, row) && u.Id != row.Id)
                .GroupBy(u => u.Id)
                .Select(g => g.First())
                .ToList();

            var parameters = new DialogParameters
            {
                { "user", row },
                { "isEdit", isEdit },
                { "roles", RolesForPicker.ToList() },
                { "existingUsers", existing },
            };

            _dialogService.ShowDialog("UserEditDialog", parameters, result =>
            {
                if (result.Result != ButtonResult.OK)
                    return;

                if (isNew && !isEdit)
                {
                    _newUsers.Add(row);
                    PagedUsers.AddPending(row);
                    SelectedUser = row;
                }

                _dirtyUsers.Add(row);
                UnsavedCount = _dirtyUsers.Count;
                MessageQueue.Enqueue(isEdit ? "用户已修改，保存后写入数据库" : "用户已新增，保存后写入数据库");
            });
        }

        private void DeleteCmd(UserRow? row)
        {
            if (row == null)
                return;

            if (string.Equals(row.UserName, AppSession.UserName, StringComparison.OrdinalIgnoreCase))
            {
                MessageQueue.Enqueue("不能删除当前登录用户");
                return;
            }

            var isPending = _newUsers.Remove(row);
            _dirtyUsers.Remove(row);

            try
            {
                if (isPending)
                {
                    PagedUsers.RemovePending(row);
                }
                else
                {
                    _repository.Delete(row.Entity);
                    _ = PagedUsers.RefreshAsync();
                }

                if (ReferenceEquals(SelectedUser, row))
                    SelectedUser = null;

                UnsavedCount = _dirtyUsers.Count;
                MessageQueue.Enqueue($"已删除用户「{row.UserName}」");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"删除失败：{ex.Message}");
            }
        }

        private void BatchDeleteCmd(IList? selected)
        {
            var rows = selected?.OfType<UserRow>().ToList();
            if (rows == null || rows.Count == 0)
                return;

            if (rows.Any(r => string.Equals(r.UserName, AppSession.UserName, StringComparison.OrdinalIgnoreCase)))
            {
                MessageQueue.Enqueue("不能删除当前登录用户，请取消选中后重试");
                return;
            }

            var pending = new List<UserRow>();
            var persisted = new List<UserRow>();
            foreach (var row in rows)
            {
                if (_newUsers.Remove(row))
                    pending.Add(row);
                else
                    persisted.Add(row);
                _dirtyUsers.Remove(row);
            }

            try
            {
                foreach (var row in pending)
                    PagedUsers.RemovePending(row);

                if (persisted.Count > 0)
                {
                    _repository.DeleteRange(persisted.Select(r => r.Entity).ToList());
                    _ = PagedUsers.RefreshAsync();
                }

                SelectedUser = null;
                UnsavedCount = _dirtyUsers.Count;
                MessageQueue.Enqueue($"已删除 {rows.Count} 个用户");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"批量删除失败：{ex.Message}");
            }
        }

        /// <summary>重置密码为默认值 123456，立即写库（同删除立即生效）</summary>
        private void ResetPasswordCmd(UserRow? row)
        {
            if (row == null)
                return;

            try
            {
                var entity = row.Entity;
                entity.PasswordHash = PasswordHasher.Hash("123456");
                entity.UpdateTime = DateTime.Now;
                entity.UpdateUser = AppSession.UserName;
                _repository.Update(entity);
                MessageQueue.Enqueue($"已将「{row.UserName}」的密码重置为 123456，请告知用户及时修改");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"重置密码失败：{ex.Message}");
            }
        }

        private async Task SaveAsync()
        {
            if (_dirtyUsers.Count == 0)
            {
                MessageQueue.Enqueue("没有需要保存的更改");
                return;
            }

            var invalid = _dirtyUsers.FirstOrDefault(u =>
                string.IsNullOrWhiteSpace(u.UserName) || u.RoleId == Guid.Empty);
            if (invalid != null)
            {
                MessageQueue.Enqueue("存在未填写完整的用户，请先编辑补全（账号、角色必填）");
                return;
            }

            // 账号唯一性校验（包含新增行之间）
            var dup = _dirtyUsers
                .GroupBy(u => u.UserName.Trim(), StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(g => g.Count() > 1);
            if (dup != null)
            {
                MessageQueue.Enqueue($"存在重复账号「{dup.Key}」，请修改后保存");
                return;
            }

            var operatorName = string.IsNullOrEmpty(AppSession.UserName) ? "system" : AppSession.UserName;
            var addedRows = _newUsers.ToList();
            var updatedRows = _dirtyUsers.Where(u => !_newUsers.Contains(u)).ToList();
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

                _newUsers.Clear();
                _dirtyUsers.Clear();
                UnsavedCount = 0;
                LastSavedTime = now;

                PagedUsers.ClearPending();
                await PagedUsers.ReloadAsync(1);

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
