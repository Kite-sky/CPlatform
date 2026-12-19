using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Model.Model
{
    /// <summary>
    /// 用户实体：登录账号，归属一个角色；密码以 salt:hash 形式存储。
    /// </summary>
    [Table("user")]
    public class User : EntityBase
    {
        [Description("登录账号")]
        [Browsable(true)]
        [Column("user_name", TypeName = "varchar(50)")]
        [Required]
        public string UserName { get; set; } = string.Empty;

        [Description("姓名")]
        [Browsable(true)]
        [Column("display_name", TypeName = "varchar(50)")]
        public string? DisplayName { get; set; }

        [Description("密码 salt:hash")]
        [Column("password_hash", TypeName = "varchar(200)")]
        public string PasswordHash { get; set; } = string.Empty;

        [Description("邮箱")]
        [Column("email", TypeName = "varchar(100)")]
        public string? Email { get; set; }

        [Description("手机号")]
        [Column("phone", TypeName = "varchar(20)")]
        public string? Phone { get; set; }

        [Description("备注")]
        [Column("remark", TypeName = "varchar(255)")]
        public string? Remark { get; set; }

        [Description("角色Id")]
        [Column("role_id")]
        public Guid RoleId { get; set; }

        [Description("是否启用")]
        [Column("is_enabled")]
        public bool IsEnabled { get; set; } = true;

        [Description("最后登录时间")]
        [Column("last_login_time")]
        public DateTime? LastLoginTime { get; set; }

        /// <summary>导航属性：所属角色</summary>
        [ForeignKey(nameof(RoleId))]
        public Role? Role { get; set; }
    }
}
