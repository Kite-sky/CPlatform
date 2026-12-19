using Platform.Model.Model;
using PropertyChanged;

namespace Platform.Client.Models.Entity
{
    /// <summary>
    /// 设备类型表的 UI 行模型。
    /// 与 <see cref="Platform.Model.Model.DeviceType"/> 实体分离：属性变更触发 INotifyPropertyChanged，
    /// 编辑弹窗写回行后表格立即刷新；实体引用 <see cref="Entity"/> 仅用于保存 / 删除时与 EF 跟踪对齐。
    /// （设备类型 / 信号分组页共用此模式，与信号配置页的 SignalRowModel 一致。）
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class DeviceTypeRow : BindableBase
    {
        public DeviceTypeRow() : this(new DeviceType())
        {
        }

        public DeviceTypeRow(DeviceType entity)
        {
            Entity = entity;
            LoadFromEntity();
        }

        /// <summary>对应的实体实例（保存 / 删除时使用，保证 EF 跟踪与未编辑列不丢失）</summary>
        public DeviceType Entity { get; }

        public Guid Id => Entity.Id;

        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public DateTime? UpdateTime { get; set; }

        /// <summary>从实体读取当前值到行字段（加载 / 重置时使用）</summary>
        public void LoadFromEntity()
        {
            Name = Entity.Name;
            Code = Entity.Code;
            Description = Entity.Description;
            UpdateTime = Entity.UpdateTime;
        }

        /// <summary>把行字段写回实体（保存前调用），仅覆盖可编辑列，保留 IsDeleted / CreateUser 等</summary>
        public void ApplyToEntity()
        {
            Entity.Name = Name;
            Entity.Code = Code;
            Entity.Description = Description;
            Entity.UpdateTime = UpdateTime;
        }
    }

    /// <summary>
    /// 信号分组表的 UI 行模型，设计同 <see cref="DeviceTypeRow"/>。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class SignalGroupRow : BindableBase
    {
        public SignalGroupRow() : this(new SignalGroup())
        {
        }

        public SignalGroupRow(SignalGroup entity)
        {
            Entity = entity;
            LoadFromEntity();
        }

        /// <summary>对应的实体实例（保存 / 删除时使用，保证 EF 跟踪与未编辑列不丢失）</summary>
        public SignalGroup Entity { get; }

        public Guid Id => Entity.Id;

        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public DateTime? UpdateTime { get; set; }

        /// <summary>从实体读取当前值到行字段（加载 / 重置时使用）</summary>
        public void LoadFromEntity()
        {
            Name = Entity.Name;
            Code = Entity.Code;
            Description = Entity.Description;
            UpdateTime = Entity.UpdateTime;
        }

        /// <summary>把行字段写回实体（保存前调用），仅覆盖可编辑列，保留 IsDeleted / CreateUser 等</summary>
        public void ApplyToEntity()
        {
            Entity.Name = Name;
            Entity.Code = Code;
            Entity.Description = Description;
            Entity.UpdateTime = UpdateTime;
        }
    }
}
