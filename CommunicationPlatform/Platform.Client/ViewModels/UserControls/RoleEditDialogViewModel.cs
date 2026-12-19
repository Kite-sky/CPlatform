using Platform.Client.Models.Entity;
using PropertyChanged;

namespace Platform.Client.ViewModels.UserControls
{
    /// <summary>角色新增 / 编辑弹窗：名称、描述、图标、状态；权限在专门的「编辑权限」弹窗配置</summary>
    [AddINotifyPropertyChangedInterface]
    public class RoleEditDialogViewModel : BindableBase, IDialogAware
    {
        private RoleRow? _source;
        private readonly List<RoleRow> _existing = new();

        private string _errorMessage = string.Empty;

        /// <summary>常用图标候选（MaterialDesign PackIcon Kind）</summary>
        public string[] IconCandidates { get; } =
        {
            "ShieldAccount", "AccountEye", "AccountCog", "AccountKey",
            "Shield", "ShieldCheck", "ShieldCrown", "ShieldHalfFull",
        };

        public RoleEditDialogViewModel()
        {
            SaveCommand = new DelegateCommand(SaveCmd);
            RequestCloseCommand = new DelegateCommand(Close);
        }

        public DialogCloseListener RequestClose { get; }

        #region 表单字段

        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = "ShieldAccount";
        public bool IsEnabled { get; set; } = true;

        #endregion 表单字段

        #region 状态

        public bool IsEdit { get; private set; }

        [DependsOn(nameof(IsEdit))]
        public string Title => IsEdit ? "编辑角色" : "新增角色";

        [DependsOn(nameof(IsEdit))]
        public string Subtitle => IsEdit
            ? "修改后的信息会先写回列表，点击工具栏「保存」后统一入库。"
            : "新角色会先加入列表，点击工具栏「保存」后统一入库。权限可通过「编辑权限」配置。";

        public bool CanEditName { get; private set; } = true;

        public string ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        [DependsOn(nameof(ErrorMessage))]
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        #endregion 状态

        #region 命令

        public DelegateCommand SaveCommand { get; }
        public DelegateCommand RequestCloseCommand { get; }

        #endregion 命令

        public void OnDialogOpened(IDialogParameters parameters)
        {
            _source = parameters.GetValue<RoleRow?>("role")
                ?? throw new InvalidOperationException("角色弹窗缺少 role 参数");
            IsEdit = parameters.GetValue<bool>("isEdit");

            _existing.Clear();
            var existing = parameters.GetValue<List<RoleRow>?>("existingRoles");
            if (existing != null)
                _existing.AddRange(existing);

            Name = _source.Name;
            Description = _source.Description;
            Icon = _source.Icon;
            IsEnabled = _source.IsEnabled;
            // 系统预置角色名称不可改，避免破坏种子 / 登录约定
            CanEditName = !_source.IsSystem;
            ErrorMessage = string.Empty;

            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(Subtitle));
            RaisePropertyChanged(nameof(CanEditName));
        }

        public bool CanCloseDialog() => true;

        public void OnDialogClosed()
        {
        }

        private void SaveCmd()
        {
            if (_source is null)
                return;

            var error = Validate();
            if (error != null)
            {
                ErrorMessage = error;
                return;
            }

            Apply();
            RequestClose.Invoke(new DialogResult(ButtonResult.OK));
        }

        private void Close() => RequestClose.Invoke(new DialogResult(ButtonResult.Cancel));

        private void Apply()
        {
            if (_source is null)
                return;

            if (CanEditName)
                _source.Name = Name.Trim();
            _source.Description = Description?.Trim() ?? string.Empty;
            _source.Icon = string.IsNullOrWhiteSpace(Icon) ? "ShieldAccount" : Icon.Trim();
            _source.IsEnabled = IsEnabled;
        }

        private string? Validate()
        {
            var name = Name?.Trim() ?? string.Empty;
            if (name.Length == 0)
                return "角色名称不能为空";
            if (name.Length > 50)
                return "角色名称最长 50 个字符";
            if (Description?.Length > 255)
                return "描述最长 255 个字符";

            if (CanEditName && _existing.Any(r => string.Equals(r.Name?.Trim(), name, StringComparison.Ordinal)))
                return $"角色名称「{name}」已存在，请换一个";

            return null;
        }
    }
}
