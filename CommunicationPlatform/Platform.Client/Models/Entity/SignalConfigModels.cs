using PropertyChanged;
using System.Collections.ObjectModel;

namespace Platform.Client.Models.Entity
{
    /// <summary>
    /// 信号配置页左侧设备树的一级节点：设备类型。
    /// 只承载界面分组，不映射数据库表。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class DeviceTypeNode : BindableBase
    {
        /// <summary>设备类型名称（如 水冷机）</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>类型图标（MaterialDesign PackIcon Kind）</summary>
        public string Icon { get; set; } = "CubeOutline";

        /// <summary>是否展开二级设备列表</summary>
        public bool IsExpanded { get; set; } = true;

        /// <summary>该类型下的设备（已按搜索 / 在线筛选）</summary>
        public ObservableCollection<DeviceNode> Devices { get; } = new();
    }

    /// <summary>
    /// 设备树二级节点：一台设备。除名称外还带通信方式与连接地址，
    /// 便于不进入详情就确认配置是否重复。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class DeviceNode : BindableBase
    {
        /// <summary>对应 device 表主键</summary>
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        /// <summary>设备类型名称，与一级节点一致</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>通信类型显示名（Modbus TCP / S7 / OPC UA / Modbus RTU）</summary>
        public string ProtocolName { get; set; } = string.Empty;

        /// <summary>连接地址：IP:端口 或 COM 口</summary>
        public string Address { get; set; } = string.Empty;

        public bool IsOnline { get; set; }

        public bool IsSelected { get; set; }

        /// <summary>信号总数（用于树节点徽章与摘要）</summary>
        public int SignalCount { get; set; }

        public int EnabledCount { get; set; }

        public int AlarmCount { get; set; }

        /// <summary>该设备的信号明细（来自 device_signal 表）</summary>
        public List<SignalRowModel> Signals { get; } = new();

        [DependsOn(nameof(ProtocolName), nameof(Address))]
        public string ConnectionText => string.IsNullOrWhiteSpace(Address)
            ? ProtocolName
            : $"{ProtocolName} · {Address}";

        [DependsOn(nameof(IsOnline))]
        public string StatusText => IsOnline ? "在线" : "离线";
    }

    /// <summary>信号表的实时值状态，决定数值颜色</summary>
    public enum SignalValueLevel
    {
        Normal,
        Warning,
        Alarm,
    }

    /// <summary>信号表的一行，对应 device_signal 表；实时值与报警等级不落库</summary>
    [AddINotifyPropertyChangedInterface]
    public class SignalRowModel : BindableBase
    {
        private bool _isEnabled = true;

        /// <summary>对应 device_signal 表主键；新增未保存时为 Guid.Empty</summary>
        public Guid Id { get; set; }

        /// <summary>所属设备主键</summary>
        public Guid DeviceId { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Group { get; set; } = string.Empty;

        public string DataType { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string Unit { get; set; } = string.Empty;

        public string Range { get; set; } = string.Empty;

        public string AlarmRange { get; set; } = string.Empty;

        public string Sampling { get; set; } = string.Empty;

        public string Access { get; set; } = string.Empty;

        /// <summary>备注（弹窗可编辑，表格不展示；落库时对应信号表备注列）</summary>
        public string Note { get; set; } = string.Empty;

        public string RealtimeValue { get; set; } = string.Empty;

        public SignalValueLevel Level { get; set; }

        /// <summary>启用开关。切换时通知外部累计未保存项</summary>
        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                if (SetProperty(ref _isEnabled, value))
                    EnabledChanged?.Invoke(this);
            }
        }

        /// <summary>实时值文字颜色：正常绿、越限橙、报警红</summary>
        [DependsOn(nameof(Level))]
        public string RealtimeColor => Level switch
        {
            SignalValueLevel.Warning => "#EF6C00",
            SignalValueLevel.Alarm => "#D32F2F",
            _ => "#2E7D32",
        };

        public event Action<SignalRowModel>? EnabledChanged;
    }

    /// <summary>信号筛选药丸：分组名 + 条数 + 选中态</summary>
    [AddINotifyPropertyChangedInterface]
    public class SignalGroupChip : BindableBase
    {
        public string Name { get; set; } = string.Empty;

        public int Count { get; set; }

        public bool IsSelected { get; set; }

        [DependsOn(nameof(Name), nameof(Count))]
        public string Display => $"{Name} {Count}";
    }
}
