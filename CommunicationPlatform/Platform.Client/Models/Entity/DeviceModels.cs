using Platform.Model.Model;
using PropertyChanged;

namespace Platform.Client.Models.Entity
{
    /// <summary>
    /// 设备表的 UI 行模型，与信号配置页的 <c>SignalRowModel</c> 及字典页的行模型保持一致：
    /// 继承 <see cref="BindableBase"/> 并由 PropertyChanged.Fody 织入属性通知，
    /// 编辑弹窗写回行后表格立即刷新；实体引用 <see cref="Entity"/> 仅用于保存 / 删除时与 EF 跟踪对齐。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class DeviceRow : BindableBase
    {
        public DeviceRow() : this(new Device())
        {
        }

        public DeviceRow(Device entity)
        {
            Entity = entity;
            LoadFromEntity();
        }

        /// <summary>对应的实体实例（保存 / 删除时使用，保证 EF 跟踪与未编辑列不丢失）</summary>
        public Device Entity { get; }

        public Guid Id => Entity.Id;

        public string Name { get; set; } = string.Empty;

        public DeviceTypes DeviceType { get; set; }

        public ProtocolTypes ProtocolType { get; set; }

        public string IpAddress { get; set; } = string.Empty;

        public ushort? Port { get; set; }

        public string Comments { get; set; } = string.Empty;

        // TODO: 运行时状态接入后改为真实值；当前与界面预览一致默认离线
        public string Status { get; set; } = "离线";

        // TODO: 运行时状态接入后改为真实最后通信时间
        public DateTime? LastCommunicationTime { get; set; }

        /// <summary>从实体读取当前值到行字段（加载 / 重置时使用）</summary>
        public void LoadFromEntity()
        {
            Name = Entity.Name ?? string.Empty;
            DeviceType = Entity.DeviceType;
            ProtocolType = Entity.ProtocolType;
            IpAddress = Entity.IpAddress ?? string.Empty;
            Port = Entity.Port;
            Comments = Entity.Comments ?? string.Empty;
        }

        /// <summary>把行字段写回实体（保存前调用），仅覆盖可编辑列，保留 IsDeleted / CreateUser 等</summary>
        public void ApplyToEntity()
        {
            Entity.Name = Name;
            Entity.DeviceType = DeviceType;
            Entity.ProtocolType = ProtocolType;
            Entity.IpAddress = string.IsNullOrWhiteSpace(IpAddress) ? null : IpAddress;
            Entity.Port = Port;
            Entity.Comments = string.IsNullOrWhiteSpace(Comments) ? null : Comments;
        }
    }
}
