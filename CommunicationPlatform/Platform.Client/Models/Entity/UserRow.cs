using Platform.Model.Model;
using PropertyChanged;

namespace Platform.Client.Models.Entity
{
    /// <summary>用户表 UI 行模型（同 DeviceRow 范式）：编辑弹窗写回行后表格即时刷新</summary>
    [AddINotifyPropertyChangedInterface]
    public class UserRow : BindableBase
    {
        public UserRow() : this(new User())
        {
        }

        public UserRow(User entity)
        {
            Entity = entity;
            LoadFromEntity();
        }

        public User Entity { get; }

        public Guid Id => Entity.Id;

        public string UserName { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public Guid RoleId { get; set; }

        /// <summary>角色名称（显示用，由 VM / 弹窗赋值）</summary>
        public string RoleName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string Remark { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public DateTime? LastLoginTime { get; set; }

        public DateTime CreateTime => Entity.CreateTime;

        [DependsOn(nameof(IsEnabled))]
        public string StatusText => IsEnabled ? "启用" : "停用";

        public void LoadFromEntity()
        {
            UserName = Entity.UserName ?? string.Empty;
            DisplayName = Entity.DisplayName ?? string.Empty;
            RoleId = Entity.RoleId;
            RoleName = Entity.Role?.Name ?? string.Empty;
            Email = Entity.Email ?? string.Empty;
            Phone = Entity.Phone ?? string.Empty;
            Remark = Entity.Remark ?? string.Empty;
            IsEnabled = Entity.IsEnabled;
            LastLoginTime = Entity.LastLoginTime;
        }

        public void ApplyToEntity()
        {
            Entity.UserName = UserName.Trim();
            Entity.DisplayName = string.IsNullOrWhiteSpace(DisplayName) ? null : DisplayName.Trim();
            Entity.RoleId = RoleId;
            Entity.Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim();
            Entity.Phone = string.IsNullOrWhiteSpace(Phone) ? null : Phone.Trim();
            Entity.Remark = string.IsNullOrWhiteSpace(Remark) ? null : Remark.Trim();
            Entity.IsEnabled = IsEnabled;
        }
    }
}
