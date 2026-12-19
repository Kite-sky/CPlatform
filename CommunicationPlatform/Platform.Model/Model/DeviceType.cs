using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Model.Model
{
    /// <summary>
    /// 设备类型字典：供「设备类型」页维护，独立于设备记录， 名称与编码用于归类与查询，删除类型不会影响已有设备。
    /// </summary>
    [Table("device_type")]
    public class DeviceType : EntityBase
    {
        [Description("类型名称")]
        [Column("name", TypeName = "varchar(50)")]
        [Required]
        public string Name { get; set; } = string.Empty;

        [Description("类型编码")]
        [Column("code", TypeName = "varchar(32)")]
        [Required]
        public string Code { get; set; } = string.Empty;

        [Description("描述")]
        [Column("description", TypeName = "varchar(255)")]
        public string Description { get; set; } = string.Empty;
    }
}
