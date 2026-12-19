namespace Platform.Client.Models.Entity
{
    /// <summary>
    /// 权限目录（方案 A：模块级粒度）。统一定义全部权限码、菜单权限树与默认角色权限，
    /// 供登录种子、角色管理权限树、权限校验共用，避免散落硬编码。
    /// </summary>
    public static class PermissionCatalog
    {
        public const string DashboardView = "dashboard:view";
        public const string DeviceManage = "device:manage";
        public const string SignalManage = "signal:manage";
        public const string SystemManage = "system:manage";
        public const string UserManage = "user:manage";
        public const string DataRealtime = "data:realtime";
        public const string DataHistory = "data:history";
        public const string AlarmAck = "alarm:ack";

        /// <summary>全部权限码</summary>
        public static readonly string[] All =
        {
            DashboardView, DeviceManage, SignalManage, SystemManage, UserManage,
            DataRealtime, DataHistory, AlarmAck,
        };

        /// <summary>管理员：全部权限</summary>
        public static readonly string[] Administrator = All;

        /// <summary>操作员：只读监控与数据查看</summary>
        public static readonly string[] Operator = { DataRealtime, DataHistory, AlarmAck };

        /// <summary>分号分隔串 → 权限码集合</summary>
        public static HashSet<string> Deserialize(string? value)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(value))
                return set;
            foreach (var code in value.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var c = code.Trim();
                if (c.Length > 0)
                    set.Add(c);
            }
            return set;
        }

        /// <summary>权限码集合 → 分号分隔串（去重、按 All 顺序）</summary>
        public static string Serialize(IEnumerable<string> codes)
        {
            var set = new HashSet<string>(codes.Where(c => !string.IsNullOrWhiteSpace(c)), StringComparer.Ordinal);
            var ordered = All.Where(set.Contains).Concat(set.Except(All, StringComparer.Ordinal));
            return string.Join(';', ordered);
        }

        /// <summary>
        /// 构建权限树定义：与系统菜单一致（首页、实时监控、设备管理、信号管理、系统设置），
        /// 并补充菜单外的功能权限组（历史数据、告警确认），保证全部 8 个权限码都能在树上配置。
        /// 分组节点 <see cref="PermissionNode.Code"/> 为 null，状态由子节点聚合（三态）。
        /// </summary>
        public static PermissionNode BuildTree() => new()
        {
            Label = "root",
            Children =
            {
                new() { Label = "首页", Code = DashboardView },
                new() { Label = "实时监控", Code = DataRealtime },
                new()
                {
                    Label = "设备管理",
                    Children =
                    {
                        new() { Label = "设备类型", Code = DeviceManage },
                        new() { Label = "所有设备", Code = DeviceManage },
                    },
                },
                new()
                {
                    Label = "信号管理",
                    Children =
                    {
                        new() { Label = "信号分组", Code = SignalManage },
                        new() { Label = "所有信号", Code = SignalManage },
                    },
                },
                new()
                {
                    Label = "系统设置",
                    Children =
                    {
                        new() { Label = "用户管理", Code = UserManage },
                        new() { Label = "角色管理", Code = SystemManage },
                    },
                },
                new()
                {
                    Label = "数据与告警",
                    Children =
                    {
                        new() { Label = "历史数据", Code = DataHistory },
                        new() { Label = "告警确认", Code = AlarmAck },
                    },
                },
            },
        };
    }

    /// <summary>权限树节点定义（不可变数据）：Code 为 null 表示纯分组节点</summary>
    public sealed class PermissionNode
    {
        public string Label { get; init; } = string.Empty;
        public string? Code { get; init; }
        public List<PermissionNode> Children { get; init; } = new();
    }
}
