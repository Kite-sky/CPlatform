using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Model.Model
{
    /// <summary>
    /// 信号分组字典：供「信号分组」页维护。
    /// 设备信号的 group_name 保存分组名称，分组本身独立于信号记录，删除分组不会影响已有信号。
    /// </summary>
    [Table("signal_group")]
    public class SignalGroup : EntityBase
    {
        [Description("分组名称")]
        [Column("name", TypeName = "varchar(50)")]
        [Required]
        public string Name { get; set; } = string.Empty;

        [Description("分组编码")]
        [Column("code", TypeName = "varchar(32)")]
        [Required]
        public string Code { get; set; } = string.Empty;

        [Description("描述")]
        [Column("description", TypeName = "varchar(255)")]
        public string Description { get; set; } = string.Empty;
    }
}
