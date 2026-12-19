using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Model.Model
{
    /// <summary>
    /// 设备信号配置实体。实时值与报警等级属于运行时采集结果，不在此表保存。
    /// </summary>
    [Table("device_signal")]
    public class DeviceSignal : EntityBase
    {
        [Column("device_id")]
        public Guid DeviceId { get; set; }

        [Description("信号编码")]
        [Column("code", TypeName = "varchar(32)")]
        [Required]
        public string Code { get; set; } = string.Empty;

        [Description("信号名称")]
        [Column("name", TypeName = "varchar(50)")]
        [Required]
        public string Name { get; set; } = string.Empty;

        [Description("分组")]
        [Column("group_name", TypeName = "varchar(20)")]
        public string GroupName { get; set; } = string.Empty;

        [Description("数据类型")]
        [Column("data_type", TypeName = "varchar(20)")]
        public string DataType { get; set; } = string.Empty;

        [Description("寄存器地址")]
        [Column("address", TypeName = "varchar(100)")]
        public string Address { get; set; } = string.Empty;

        [Description("单位")]
        [Column("unit", TypeName = "varchar(20)")]
        public string Unit { get; set; } = string.Empty;

        [Description("量程")]
        [Column("range_text", TypeName = "varchar(50)")]
        public string RangeText { get; set; } = string.Empty;

        [Description("报警范围")]
        [Column("alarm_range", TypeName = "varchar(50)")]
        public string AlarmRange { get; set; } = string.Empty;

        [Description("采样周期")]
        [Column("sampling", TypeName = "varchar(20)")]
        public string Sampling { get; set; } = string.Empty;

        [Description("读写权限 R/RW")]
        [Column("access", TypeName = "varchar(10)")]
        public string Access { get; set; } = "R";

        [Description("备注")]
        [Column("note", TypeName = "varchar(255)")]
        public string Note { get; set; } = string.Empty;

        [Description("启用")]
        [Column("is_enabled")]
        public bool IsEnabled { get; set; } = true;

        public Device? Device { get; set; }
    }
}
