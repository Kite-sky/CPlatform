using Platform.Model.Model;
using PropertyChanged;

namespace Platform.Client.Models.Entity
{
    /// <summary>角色表 UI 行模型（同 DeviceRow 范式）</summary>
    [AddINotifyPropertyChangedInterface]
    public class RoleRow : BindableBase
    {
        public RoleRow() : this(new Role())
        {
        }

        public RoleRow(Role entity)
        {
            Entity = entity;
            LoadFromEntity();
        }

        public Role Entity { get; }

        public Guid Id => Entity.Id;

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Icon { get; set; } = "ShieldAccount";

        public bool IsEnabled { get; set; } = true;

        public bool IsSystem => Entity.IsSystem;

        /// <summary>权限码分号串（与实体 Permissions 同步）</summary>
        public string Permissions { get; set; } = string.Empty;

        /// <summary>该角色下的用户数（由 VM 加载后填充，显示用）</summary>
        public int UserCount { get; set; }

        [DependsOn(nameof(Permissions))]
        public int PermissionCount => PermissionCatalog.Deserialize(Permissions).Count;

        [DependsOn(nameof(IsEnabled))]
        public string StatusText => IsEnabled ? "启用" : "停用";

        public void LoadFromEntity()
        {
            Name = Entity.Name ?? string.Empty;
            Description = Entity.Description ?? string.Empty;
            Icon = string.IsNullOrWhiteSpace(Entity.Icon) ? "ShieldAccount" : Entity.Icon;
            IsEnabled = Entity.IsEnabled;
            Permissions = Entity.Permissions ?? string.Empty;
        }

        public void ApplyToEntity()
        {
            Entity.Name = Name.Trim();
            Entity.Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
            Entity.Icon = string.IsNullOrWhiteSpace(Icon) ? "ShieldAccount" : Icon.Trim();
            Entity.IsEnabled = IsEnabled;
            Entity.Permissions = Permissions ?? string.Empty;
        }
    }
}
