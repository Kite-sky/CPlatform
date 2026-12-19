using Platform.Client.Models.Entity;
using Platform.Client.Services;
using Platform.Model.Model;
using Platform.Model.Repository;
using PropertyChanged;

namespace Platform.Client.ViewModels
{
    /// <summary>
    /// 登录：账号 + 密码校验用户表，角色与权限由用户所属角色派生（单角色模型）。
    /// 校验通过后写入 AppSession 并触发 LoginSucceeded 关闭登录窗。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class LoginViewModel : BindableBase
    {
        private readonly IRepositoryBase<User> _userRepository;
        private readonly IRepositoryBase<Role> _roleRepository;

        private string _userName = string.Empty;

        public string UserName
        {
            get => _userName;
            set
            {
                if (SetProperty(ref _userName, value)) ErrorMessage = null;
            }
        }

        private string _password = string.Empty;

        public string Password
        {
            get => _password;
            set
            {
                if (SetProperty(ref _password, value)) ErrorMessage = null;
            }
        }

        public string? ErrorMessage { get; set; }

        [DependsOn(nameof(ErrorMessage))]
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        public AsyncDelegateCommand LoginCommand { get; }

        /// <summary>登录成功（校验通过且会话已写入）</summary>
        public event Action? LoginSucceeded;

        public LoginViewModel(IRepositoryBase<User> userRepository, IRepositoryBase<Role> roleRepository)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            LoginCommand = new AsyncDelegateCommand(OnLoginAsync);
        }

        private async Task OnLoginAsync()
        {
            ErrorMessage = null;

            var name = UserName?.Trim() ?? string.Empty;
            if (name.Length == 0)
            {
                ErrorMessage = "请输入账号";
                return;
            }

            if (string.IsNullOrEmpty(Password))
            {
                ErrorMessage = "请输入密码";
                return;
            }

            User? user;
            Role? role;
            try
            {
                user = await _userRepository.FirstOrDefaultAsync(u => u.UserName == name);
                role = user == null ? null : await _roleRepository.FirstOrDefaultAsync(r => r.Id == user.RoleId);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"登录失败：{ex.Message}";
                return;
            }

            if (user == null || !PasswordHasher.Verify(Password, user.PasswordHash))
            {
                ErrorMessage = "账号或密码错误";
                return;
            }

            if (!user.IsEnabled)
            {
                ErrorMessage = "该账号已被停用";
                return;
            }

            if (role == null)
            {
                ErrorMessage = "该账号未分配角色，请联系管理员";
                return;
            }

            if (!role.IsEnabled)
            {
                ErrorMessage = $"账号所属角色「{role.Name}」已被停用";
                return;
            }

            // 更新最后登录时间
            try
            {
                user.LastLoginTime = DateTime.Now;
                user.UpdateTime = DateTime.Now;
                _userRepository.Update(user);
            }
            catch
            {
                // 登录时间写入失败不阻断登录
            }

            var permissions = PermissionCatalog.Deserialize(role.Permissions);
            AppSession.SignIn(user.UserName, role.Name, role.Description ?? string.Empty, permissions);
            LoginSucceeded?.Invoke();
        }
    }
}
