using Platform.Client.Models.Entity;
using PropertyChanged;

namespace Platform.Client.ViewModels.UserControls
{
    /// <summary>
    /// 用户新增 / 编辑弹窗：编辑本身上字段，点确定写回列表行，由工具栏保存统一入库。
    /// 新增时需要填写初始密码（两次确认），编辑时不修改密码。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class UserEditDialogViewModel : BindableBase, IDialogAware
    {
        private UserRow? _source;
        private readonly List<UserRow> _existing = new();

        private string _errorMessage = string.Empty;

        public UserEditDialogViewModel()
        {
            SaveCommand = new DelegateCommand(SaveCmd);
            RequestCloseCommand = new DelegateCommand(Close);
        }

        public DialogCloseListener RequestClose { get; }

        #region 表单字段

        public string UserName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Remark { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;

        /// <summary>可选角色</summary>
        public List<RoleRow> Roles { get; } = new();

        public RoleRow? SelectedRole { get; set; }

        /// <summary>新增时的初始密码</summary>
        public string InitialPassword { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;

        #endregion 表单字段

        #region 状态

        public bool IsEdit { get; private set; }

        [DependsOn(nameof(IsEdit))]
        public bool IsNew => !IsEdit;

        [DependsOn(nameof(IsEdit))]
        public string Title => IsEdit ? "编辑用户" : "新增用户";

        [DependsOn(nameof(IsEdit))]
        public string Subtitle => IsEdit
            ? "修改后的信息会先写回列表，点击工具栏「保存」后统一入库。"
            : "新用户会先加入列表，点击工具栏「保存」后统一入库。";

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
            _source = parameters.GetValue<UserRow?>("user")
                ?? throw new InvalidOperationException("用户弹窗缺少 user 参数");
            IsEdit = parameters.GetValue<bool>("isEdit");

            Roles.Clear();
            var roles = parameters.GetValue<List<RoleRow>?>("roles");
            if (roles != null)
                Roles.AddRange(roles);

            _existing.Clear();
            var existing = parameters.GetValue<List<UserRow>?>("existingUsers");
            if (existing != null)
                _existing.AddRange(existing);

            UserName = _source.UserName;
            DisplayName = _source.DisplayName;
            Email = _source.Email;
            Phone = _source.Phone;
            Remark = _source.Remark;
            IsEnabled = _source.IsEnabled;
            SelectedRole = Roles.FirstOrDefault(r => r.Id == _source.RoleId) ?? Roles.FirstOrDefault();
            InitialPassword = string.Empty;
            ConfirmPassword = string.Empty;
            ErrorMessage = string.Empty;

            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(Subtitle));
            RaisePropertyChanged(nameof(IsNew));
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
            if (_source is null || SelectedRole is null)
                return;

            _source.UserName = UserName.Trim();
            _source.DisplayName = DisplayName?.Trim() ?? string.Empty;
            _source.Email = Email?.Trim() ?? string.Empty;
            _source.Phone = Phone?.Trim() ?? string.Empty;
            _source.Remark = Remark?.Trim() ?? string.Empty;
            _source.IsEnabled = IsEnabled;
            _source.RoleId = SelectedRole.Id;
            _source.RoleName = SelectedRole.Name;

            // 新增时把初始密码写入实体（行模型不暴露密码字段，直接写实体）
            if (IsNew)
            {
                _source.Entity.PasswordHash = Platform.Client.Services.PasswordHasher.Hash(InitialPassword);
            }
        }

        private string? Validate()
        {
            var userName = UserName?.Trim() ?? string.Empty;
            if (userName.Length == 0)
                return "登录账号不能为空";
            if (userName.Length > 50)
                return "登录账号最长 50 个字符";

            if (DisplayName?.Length > 50)
                return "姓名最长 50 个字符";
            if (Email?.Length > 100)
                return "邮箱最长 100 个字符";
            if (Phone?.Length > 20)
                return "手机号最长 20 个字符";
            if (Remark?.Length > 255)
                return "备注最长 255 个字符";

            if (SelectedRole is null)
                return "请选择角色";

            if (_existing.Any(u => string.Equals(u.UserName?.Trim(), userName, StringComparison.OrdinalIgnoreCase)))
                return $"账号「{userName}」已存在，请换一个";

            if (IsNew)
            {
                if (string.IsNullOrEmpty(InitialPassword))
                    return "请输入初始密码";
                if (InitialPassword.Length < 6)
                    return "初始密码至少 6 位";
                if (!string.Equals(InitialPassword, ConfirmPassword, StringComparison.Ordinal))
                    return "两次输入的密码不一致";
            }

            return null;
        }
    }
}
