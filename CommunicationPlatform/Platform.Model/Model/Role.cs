using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Model.Model
{
    /// <summary>
    /// 角色实体：权限集合以分号分隔的权限码字符串存储（方案 A：模块级粒度），
    /// 由 Client 层的 PermissionCatalog 负责序列化 / 反序列化。
    /// </summary>
    [Table("role")]
    public class Role : EntityBase
    {
        [Description("角色名称")]
        [Browsable(true)]
        [Column("name", TypeName = "varchar(50)")]
        [Required]
        public string Name { get; set; } = string.Empty;

        [Description("描述")]
        [Browsable(true)]
        [Column("description", TypeName = "varchar(255)")]
        public string? Description { get; set; }

        [Description("图标（MaterialDesign PackIcon Kind）")]
        [Column("icon", TypeName = "varchar(50)")]
        public string Icon { get; set; } = "ShieldAccount";

        [Description("是否启用")]
        [Column("is_enabled")]
        public bool IsEnabled { get; set; } = true;

        [Description("是否系统预置（预置角色不可删除）")]
        [Column("is_system")]
        public bool IsSystem { get; set; } = false;

        /// <summary>权限码集合，分号分隔，如 "dashboard:view;device:manage"</summary>
        [Column("permissions", TypeName = "varchar(500)")]
        public string Permissions { get; set; } = string.Empty;

        /// <summary>导航属性：该角色下的用户</summary>
        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
