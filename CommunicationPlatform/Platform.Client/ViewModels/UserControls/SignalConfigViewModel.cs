using MaterialDesignThemes.Wpf;
using Platform.Client.Models.Entity;
using Platform.Model.Model;
using Platform.Model.Repository;
using Platform.Shared.Util;
using Platform.Wpf;
using PropertyChanged;
using System.Collections;
using System.Collections.ObjectModel;

namespace Platform.Client.ViewModels.UserControls
{
    /// <summary>
    /// 信号配置页：左侧「设备类型 → 设备名称」两级树，右侧设备摘要 + 信号表。 设备与信号均来自数据库；device 表为空时写入一份示例设备/信号，方便首次运行。 新增、编辑走「保存」统一提交，删除立即写库（和设备管理页一致）。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    internal class SignalConfigViewModel : BindableBase
    {
        private readonly IRepositoryBase<Device> _deviceRepository;
        private readonly ISignalRepository _signalRepository;
        private readonly IRepositoryBase<SignalGroup> _groupRepository;
        private readonly IDialogService _dialogService;
        private readonly List<DeviceNode> _allDevices = new();
        private readonly List<SignalRowModel> _allSignals = new();

        // 类型节点的展开状态，重建树（搜索 / 筛选）后保持用户手动折叠的结果
        private readonly Dictionary<string, bool> _typeExpanded = new()
        {
            ["水冷机"] = true,
            ["高压电源"] = true,
            ["采集卡"] = true,
            ["变频器"] = false,
            ["CAN卡"] = false,
            ["台架"] = false,
        };

        // 已修改但未保存的信号行，按行去重
        private readonly HashSet<SignalRowModel> _dirtyRows = new();

        // 新增但尚未入库的行
        private readonly HashSet<SignalRowModel> _newSignals = new();

        private bool _isAllDevicesFilter = true;
        private bool _isOnlineFilter;
        private bool _isLoaded;
        private bool _isLoading;
        private string _deviceSearchText = string.Empty;
        private string _signalSearchText = string.Empty;
        private string _allChipText = "全部 0";
        private string _onlineChipText = "在线 0";
        private SignalGroupChip? _selectedGroup;
        private DeviceNode? _selectedDevice;

        public SignalConfigViewModel(
            IRepositoryBase<Device> deviceRepository,
            ISignalRepository signalRepository,
            IRepositoryBase<SignalGroup> groupRepository,
            IDialogService dialogService)
        {
            _deviceRepository = deviceRepository;
            _signalRepository = signalRepository;
            _groupRepository = groupRepository;
            _dialogService = dialogService;

            ToggleTypeCommand = new DelegateCommand<DeviceTypeNode>(ToggleTypeCmd);
            SelectDeviceCommand = new DelegateCommand<DeviceNode>(node => SelectDevice(node));
            ToggleExpandAllCommand = new DelegateCommand(ToggleExpandAllCmd);
            SelectGroupCommand = new DelegateCommand<SignalGroupChip>(SelectGroupCmd);
            LoadedCommand = new AsyncDelegateCommand(LoadAsync);
            SaveCommand = new AsyncDelegateCommand(SaveAsync);

            // 设计阶段占位：以下入口待后续接入
            ManageTemplateCommand = new DelegateCommand(() => { });
            ImportCommand = new DelegateCommand(() => { });
            ExportCommand = new DelegateCommand(() => { });
            AddSignalCommand = new DelegateCommand(AddSignalCmd);
            EditSignalCommand = new DelegateCommand<SignalRowModel>(OpenEditDialog);
            DeleteSignalCommand = new AsyncDelegateCommand<IList>(DeleteSignalsAsync);
            TestConnectionCommand = new DelegateCommand(() => { });
        }

        #region 绑定集合

        /// <summary>
        /// 左侧设备树（一级为设备类型）
        /// </summary>
        public ObservableCollection<DeviceTypeNode> DeviceTypes { get; } = new();

        /// <summary>
        /// 信号表分页（当前设备全量加载后内存筛选）
        /// </summary>
        public PagedListViewModel<SignalRowModel> PagedSignals { get; } = new();

        /// <summary>
        /// 当前页信号，直接绑定给表格
        /// </summary>
        public ObservableCollection<SignalRowModel> Signals => PagedSignals.Items;

        /// <summary>
        /// 信号分组筛选药丸（含「全部」）
        /// </summary>
        public ObservableCollection<SignalGroupChip> SignalGroups { get; } = new();

        public SnackbarMessageQueue MessageQueue { get; } = new(TimeSpan.FromSeconds(1.5));

        #endregion 绑定集合

        #region 状态

        /// <summary>
        /// 当前选中的设备，右侧摘要与信号表跟着切换
        /// </summary>
        public DeviceNode? SelectedDevice
        {
            get => _selectedDevice;
            private set => SetProperty(ref _selectedDevice, value);
        }

        public string DeviceSearchText
        {
            get => _deviceSearchText;
            set
            {
                // 清空按钮会把 Text 写回 null，统一收敛成空串，避免筛选时空引用
                if (SetProperty(ref _deviceSearchText, value ?? string.Empty))
                    BuildDeviceTypes();
            }
        }

        public string SignalSearchText
        {
            get => _signalSearchText;
            set
            {
                if (SetProperty(ref _signalSearchText, value ?? string.Empty))
                    ApplySignalFilter();
            }
        }

        /// <summary>
        /// 设备树「全部」筛选（与 <see cref="IsOnlineFilter"/> 互斥）
        /// </summary>
        public bool IsAllDevicesFilter
        {
            get => _isAllDevicesFilter;
            set
            {
                if (value && SetProperty(ref _isAllDevicesFilter, true))
                {
                    IsOnlineFilter = false;
                    BuildDeviceTypes();
                }
                else if (!value)
                {
                    SetProperty(ref _isAllDevicesFilter, false);
                }
            }
        }

        /// <summary>
        /// 设备树「在线」筛选（与 <see cref="IsAllDevicesFilter"/> 互斥）
        /// </summary>
        public bool IsOnlineFilter
        {
            get => _isOnlineFilter;
            set
            {
                if (value && SetProperty(ref _isOnlineFilter, true))
                {
                    IsAllDevicesFilter = false;
                    BuildDeviceTypes();
                }
                else if (!value)
                {
                    SetProperty(ref _isOnlineFilter, false);
                }
            }
        }

        public bool IsAllExpanded { get; private set; } = true;

        [DependsOn(nameof(IsAllExpanded))]
        public string ExpandAllText => IsAllExpanded ? "全部收起" : "全部展开";

        public DateTime? LastSavedTime { get; private set; }

        [DependsOn(nameof(LastSavedTime))]
        public string LastSavedText => LastSavedTime is { } saved
            ? $"最后保存 {saved:HH:mm:ss}"
            : "尚未保存";

        /// <summary>
        /// 状态栏：未保存项数
        /// </summary>
        public int UnsavedCount { get; private set; }

        [DependsOn(nameof(UnsavedCount))]
        public bool HasUnsaved => UnsavedCount > 0;

        [DependsOn(nameof(UnsavedCount))]
        public string UnsavedText => $"{UnsavedCount} 项未保存";

        public string AllChipText
        {
            get => _allChipText;
            private set => SetProperty(ref _allChipText, value);
        }

        public string OnlineChipText
        {
            get => _onlineChipText;
            private set => SetProperty(ref _onlineChipText, value);
        }

        #endregion 状态

        #region 命令

        public DelegateCommand<DeviceTypeNode> ToggleTypeCommand { get; }
        public DelegateCommand<DeviceNode> SelectDeviceCommand { get; }
        public DelegateCommand ToggleExpandAllCommand { get; }
        public DelegateCommand<SignalGroupChip> SelectGroupCommand { get; }
        public AsyncDelegateCommand LoadedCommand { get; }
        public AsyncDelegateCommand SaveCommand { get; }
        public DelegateCommand ManageTemplateCommand { get; }
        public DelegateCommand ImportCommand { get; }
        public DelegateCommand ExportCommand { get; }
        public DelegateCommand AddSignalCommand { get; }
        public DelegateCommand<SignalRowModel> EditSignalCommand { get; }
        public AsyncDelegateCommand<IList> DeleteSignalCommand { get; }
        public DelegateCommand TestConnectionCommand { get; }

        #endregion 命令

        #region 加载与映射

        private async Task LoadAsync()
        {
            if (_isLoaded || _isLoading)
                return;

            _isLoading = true;
            try
            {
                // 分组字典空表时先补齐常用分组，信号弹窗的分组下拉才有内容
                await SignalGroupViewModel.EnsureSeededAsync(_groupRepository);

                var devices = (await _deviceRepository.GetAllAsync()).ToList();
                if (devices.Count == 0)
                {
                    await SeedDemoDevicesAsync();
                    devices = (await _deviceRepository.GetAllAsync()).ToList();
                }

                var signals = (await _signalRepository.GetAllAsync()).ToList();
                var byDevice = signals
                    .GroupBy(s => s.DeviceId)
                    .ToDictionary(g => g.Key, g => g.OrderBy(s => s.Code).ToList());

                _allDevices.Clear();
                foreach (var device in devices.OrderBy(d => d.DeviceType).ThenBy(d => d.Name))
                {
                    byDevice.TryGetValue(device.Id, out var rows);
                    _allDevices.Add(MapDevice(device, rows ?? new List<DeviceSignal>()));
                }

                UpdateChipCounts();
                BuildDeviceTypes();
                if (_allDevices.Count > 0)
                    SelectDevice(_allDevices[0]);

                _isLoaded = true;
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"加载信号配置失败：{ex.Message}");
            }
            finally
            {
                _isLoading = false;
            }
        }

        private DeviceNode MapDevice(Device device, IEnumerable<DeviceSignal> signals)
        {
            var node = new DeviceNode
            {
                Id = device.Id,
                Name = device.Name ?? string.Empty,
                TypeName = EnumHelper.GetDescription(device.DeviceType),
                ProtocolName = EnumHelper.GetDescription(device.ProtocolType),
                Address = FormatDeviceAddress(device),
                // TODO: 接入连接状态后改为运行时值；device 表不保存在线状态
                IsOnline = true,
            };

            foreach (var signal in signals)
            {
                var row = MapSignal(signal);
                row.EnabledChanged += HandleSignalEnabledChanged;
                node.Signals.Add(row);
            }

            RefreshCounts(node);
            return node;
        }

        private static SignalRowModel MapSignal(DeviceSignal signal) => new()
        {
            Id = signal.Id,
            DeviceId = signal.DeviceId,
            Code = signal.Code,
            Name = signal.Name,
            Group = signal.GroupName,
            DataType = signal.DataType,
            Address = signal.Address,
            Unit = signal.Unit,
            Range = signal.RangeText,
            AlarmRange = signal.AlarmRange,
            Sampling = signal.Sampling,
            Access = signal.Access,
            Note = signal.Note,
            IsEnabled = signal.IsEnabled,
            RealtimeValue = "—",
            Level = SignalValueLevel.Normal,
        };

        private static string FormatDeviceAddress(Device device)
        {
            if (string.IsNullOrWhiteSpace(device.IpAddress))
                return "—";

            return device.Port is > 0
                ? $"{device.IpAddress}:{device.Port}"
                : device.IpAddress;
        }

        private static void RefreshCounts(DeviceNode node)
        {
            node.SignalCount = node.Signals.Count;
            node.EnabledCount = node.Signals.Count(s => s.IsEnabled);
            node.AlarmCount = node.Signals.Count(s => s.Level != SignalValueLevel.Normal);
        }

        private void RefreshAllCounts()
        {
            foreach (var device in _allDevices)
                RefreshCounts(device);

            UpdateChipCounts();
        }

        private void UpdateChipCounts()
        {
            AllChipText = $"全部 {_allDevices.Count}";
            OnlineChipText = $"在线 {_allDevices.Count(d => d.IsOnline)}";
        }

        #endregion 加载与映射

        #region 树

        /// <summary>
        /// 按搜索词 / 在线筛选重建类型节点；设备对象复用，选中态不丢
        /// </summary>
        private void BuildDeviceTypes()
        {
            var searching = !string.IsNullOrWhiteSpace(DeviceSearchText);
            var keyword = (DeviceSearchText ?? string.Empty).Trim();

            DeviceTypes.Clear();
            foreach (var group in _allDevices.GroupBy(d => d.TypeName))
            {
                var devices = group
                    .Where(d => !IsOnlineFilter || d.IsOnline)
                    .Where(d => keyword.Length == 0
                        || d.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                        || d.TypeName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (devices.Count == 0)
                    continue;

                var node = new DeviceTypeNode
                {
                    Name = group.Key,
                    IsExpanded = searching || _typeExpanded.GetValueOrDefault(group.Key, true),
                };
                foreach (var device in devices)
                    node.Devices.Add(device);

                DeviceTypes.Add(node);
            }
        }

        private void ToggleTypeCmd(DeviceTypeNode? node)
        {
            if (node is null)
                return;

            node.IsExpanded = !node.IsExpanded;
            _typeExpanded[node.Name] = node.IsExpanded;
            // 手动折叠 / 展开后同步右上角按钮文案，避免「全部收起」与实际状态不一致
            IsAllExpanded = DeviceTypes.Count > 0 && DeviceTypes.All(t => t.IsExpanded);
        }

        private void ToggleExpandAllCmd()
        {
            IsAllExpanded = !IsAllExpanded;
            foreach (var type in DeviceTypes)
            {
                type.IsExpanded = IsAllExpanded;
                _typeExpanded[type.Name] = IsAllExpanded;
            }
        }

        private void SelectDevice(DeviceNode? node)
        {
            if (node is null || ReferenceEquals(SelectedDevice, node))
                return;

            foreach (var device in _allDevices)
                device.IsSelected = ReferenceEquals(device, node);

            SelectedDevice = node;

            _allSignals.Clear();
            _allSignals.AddRange(node.Signals);
            _selectedGroup = null;
            SignalSearchText = string.Empty;
            ApplySignalFilter();

            // 选中项可能被搜索 / 筛选隐藏，展开其所属类型保证可见
            var parent = DeviceTypes.FirstOrDefault(t => t.Devices.Contains(node));
            if (parent != null)
                parent.IsExpanded = true;
        }

        #endregion 树

        #region 信号筛选与保存

        /// <summary>
        /// 先按搜索词限定范围，再按分组筛选；分组药丸的条数跟随搜索词变化
        /// </summary>
        private void ApplySignalFilter()
        {
            var keyword = (SignalSearchText ?? string.Empty).Trim();
            var scoped = _allSignals.Where(s => keyword.Length == 0
                || s.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || s.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase));

            var scopedList = scoped.ToList();
            var previous = _selectedGroup?.Name ?? "全部";
            var names = new[] { "全部" }
                .Concat(scopedList.Select(s => s.Group).Distinct())
                .ToList();
            if (!names.Contains(previous))
                previous = "全部";

            SignalGroups.Clear();
            foreach (var name in names)
            {
                SignalGroups.Add(new SignalGroupChip
                {
                    Name = name,
                    Count = name == "全部" ? scopedList.Count : scopedList.Count(s => s.Group == name),
                    IsSelected = name == previous,
                });
            }

            _selectedGroup = SignalGroups.FirstOrDefault(c => c.Name == previous);
            var visible = previous == "全部"
                ? scopedList
                : scopedList.Where(s => s.Group == previous).ToList();

            PagedSignals.SetSource(visible);
        }

        private void SelectGroupCmd(SignalGroupChip? chip)
        {
            if (chip is null || ReferenceEquals(chip, _selectedGroup))
                return;

            foreach (var group in SignalGroups)
                group.IsSelected = ReferenceEquals(group, chip);

            _selectedGroup = chip;
            ApplySignalFilter();
        }

        /// <summary>
        /// 新增一条信号：Prism 弹窗保存后才加入列表，取消不会留下空行
        /// </summary>
        private void AddSignalCmd()
        {
            if (SelectedDevice is null)
                return;

            var device = SelectedDevice;
            var row = new SignalRowModel
            {
                DeviceId = device.Id,
                Access = "R",
                IsEnabled = true,
            };
            var parameters = new DialogParameters
            {
                { "device", device },
                { "row", row },
                { "groups", LoadGroupNames() },
            };

            _dialogService.ShowDialog("SignalEditDialog", parameters, result =>
            {
                if (result.Result != ButtonResult.OK)
                    return;

                row.DeviceId = device.Id;
                row.EnabledChanged += HandleSignalEnabledChanged;
                _allSignals.Insert(0, row);
                device.Signals.Insert(0, row);
                _newSignals.Add(row);
                _dirtyRows.Add(row);
                UnsavedCount = _dirtyRows.Count;
                RefreshCounts(device);

                // 新行的分组可能不在当前筛选里，回到「全部 + 无搜索」保证可见
                SignalSearchText = string.Empty;
                _selectedGroup = null;
                ApplySignalFilter();
                MessageQueue.Enqueue("信号已新增，保存后写入数据库");
            });
        }

        /// <summary>
        /// 批量删除勾选的信号行，已入库的行立即从数据库删除
        /// </summary>
        private async Task DeleteSignalsAsync(IList? rows)
        {
            if (rows is null || rows.Count == 0)
                return;

            var targets = rows.OfType<SignalRowModel>().ToList();
            if (targets.Count == 0)
                return;

            var persistedIds = targets
                .Where(r => r.Id != Guid.Empty && !_newSignals.Contains(r))
                .Select(r => r.Id)
                .ToList();

            try
            {
                if (persistedIds.Count > 0)
                    await _signalRepository.DeleteByIdsAsync(persistedIds);
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"删除失败：{ex.Message}");
                return;
            }

            var affectedDevices = new HashSet<DeviceNode>();
            foreach (var row in targets)
            {
                row.EnabledChanged -= HandleSignalEnabledChanged;
                _newSignals.Remove(row);
                _dirtyRows.Remove(row);
                _allSignals.Remove(row);

                var device = _allDevices.FirstOrDefault(d => d.Id == row.DeviceId);
                if (device != null)
                {
                    device.Signals.Remove(row);
                    affectedDevices.Add(device);
                }
            }

            foreach (var device in affectedDevices)
                RefreshCounts(device);

            UpdateChipCounts();
            UnsavedCount = _dirtyRows.Count;
            ApplySignalFilter();
            MessageQueue.Enqueue($"已删除 {targets.Count} 个信号");
        }

        private async Task SaveAsync()
        {
            if (_dirtyRows.Count == 0)
                return;

            var invalid = _dirtyRows.FirstOrDefault(r => string.IsNullOrWhiteSpace(r.Code)
                || string.IsNullOrWhiteSpace(r.Name)
                || string.IsNullOrWhiteSpace(r.Address));
            if (invalid != null)
            {
                MessageQueue.Enqueue("存在未填写完整的信号，请先编辑补全");
                return;
            }

            var addedRows = _newSignals.ToList();
            var updatedRows = _dirtyRows
                .Where(r => !_newSignals.Contains(r) && r.Id != Guid.Empty)
                .ToList();

            try
            {
                if (addedRows.Count > 0)
                {
                    var entities = addedRows.Select(ToNewEntity).ToList();
                    await _signalRepository.AddRangeAsync(entities);
                    // 回写数据库生成的主键，后续编辑/删除按 Id 走
                    for (var i = 0; i < addedRows.Count; i++)
                        addedRows[i].Id = entities[i].Id;
                }

                if (updatedRows.Count > 0)
                {
                    var ids = updatedRows.Select(r => r.Id).ToList();
                    var entities = (await _signalRepository.GetListAsync(s => ids.Contains(s.Id)))
                        .ToDictionary(s => s.Id);
                    var now = DateTime.Now;
                    foreach (var row in updatedRows)
                    {
                        if (!entities.TryGetValue(row.Id, out var entity))
                            continue;

                        ApplyToEntity(row, entity);
                        entity.UpdateTime = now;
                    }

                    await _signalRepository.SaveChangesAsync();
                }

                _newSignals.Clear();
                _dirtyRows.Clear();
                UnsavedCount = 0;
                LastSavedTime = DateTime.Now;
                RefreshAllCounts();
                ApplySignalFilter();

                MessageQueue.Enqueue(addedRows.Count + updatedRows.Count > 0
                    ? $"保存成功：新增 {addedRows.Count}，更新 {updatedRows.Count}"
                    : "保存成功");
            }
            catch (Exception ex)
            {
                MessageQueue.Enqueue($"保存失败：{ex.Message}");
            }
        }

        private static DeviceSignal ToNewEntity(SignalRowModel row)
        {
            var entity = new DeviceSignal
            {
                Id = Guid.NewGuid(),
                CreateUser = "ui",
            };
            ApplyToEntity(row, entity);
            return entity;
        }

        private static void ApplyToEntity(SignalRowModel row, DeviceSignal entity)
        {
            entity.DeviceId = row.DeviceId;
            entity.Code = row.Code.Trim();
            entity.Name = row.Name.Trim();
            entity.GroupName = row.Group;
            entity.DataType = row.DataType;
            entity.Address = row.Address.Trim();
            entity.Unit = row.Unit;
            entity.RangeText = row.Range;
            entity.AlarmRange = row.AlarmRange;
            entity.Sampling = row.Sampling;
            entity.Access = row.Access;
            entity.Note = row.Note;
            entity.IsEnabled = row.IsEnabled;
        }

        /// <summary>
        /// 信号编辑弹窗的分组下拉数据：取自「信号分组」字典（信号按名称落到 group_name）
        /// </summary>
        private List<string> LoadGroupNames() =>
            _groupRepository.GetList(_ => true)
                .OrderBy(g => g.CreateTime)
                .Select(g => g.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct()
                .ToList();

        /// <summary>
        /// Prism 弹窗；保存后才写回行，取消不改动数据
        /// </summary>
        private void OpenEditDialog(SignalRowModel? row)
        {
            if (row is null)
                return;

            var parameters = new DialogParameters
            {
                { "row", row },
                { "groups", LoadGroupNames() },
            };
            if (SelectedDevice is not null)
                parameters.Add("device", SelectedDevice);

            _dialogService.ShowDialog("SignalEditDialog", parameters, result =>
            {
                if (result.Result != ButtonResult.OK)
                    return;

                _dirtyRows.Add(row);
                UnsavedCount = _dirtyRows.Count;

                var device = _allDevices.FirstOrDefault(d => d.Id == row.DeviceId);
                if (device != null)
                    RefreshCounts(device);

                // 分组 / 编码可能变了，重算药丸与当前列表
                ApplySignalFilter();
                MessageQueue.Enqueue("信号已修改，保存后写入数据库");
            });
        }

        #endregion 信号筛选与保存

        #region 示例数据（仅在 device 表为空时写入一次）

        private sealed record SignalTemplate(
            string Code, string Name, string Group, string DataType, string Unit,
            string Range, string AlarmRange, string Sampling, string Access);

        private static readonly SignalTemplate[] Templates =
        {
            new("temp_inlet", "入口温度", "温度", "Float", "℃", "0~60", "20~40", "1000ms", "R"),
            new("pressure", "管道压力", "压力", "Float", "MPa", "0~1.2", "0.4~0.9", "1000ms", "R"),
            new("flow", "瞬时流量", "流量", "Float", "m³/h", "0~40", "10~30", "1000ms", "R"),
            new("level", "罐体液位", "液位", "Float", "m", "0~5", "1.5~4.2", "2000ms", "R"),
            new("run_state", "运行状态", "状态", "Bool", "—", "—", "—", "500ms", "R"),
            new("set_temp", "温度设定", "温度", "Float", "℃", "0~60", "20~40", "1000ms", "RW"),
            new("temp_outlet", "出口温度", "温度", "Float", "℃", "0~60", "20~40", "1000ms", "R"),
            new("current", "运行电流", "电气", "Float", "A", "0~50", "0~40", "1000ms", "R"),
            new("voltage", "母线电压", "电气", "Float", "V", "0~420", "360~400", "1000ms", "R"),
            new("alarm_code", "报警代码", "状态", "Int16", "—", "—", "—", "2000ms", "R"),
            new("run_hours", "累计运行", "状态", "Int32", "h", "0~99999", "—", "5000ms", "R"),
            new("comm_state", "通信状态", "状态", "Bool", "—", "—", "—", "1000ms", "R"),
        };

        private async Task SeedDemoDevicesAsync()
        {
            var seeds = new (Platform.Model.Model.DeviceTypes Type, string Name, ProtocolTypes Protocol, string Ip, ushort? Port, int Count)[]
            {
                (Platform.Model.Model.DeviceTypes.WaterCoolDevice, "1#水冷机", ProtocolTypes.ModbusTcp, "192.168.1.11", 502, 12),
                (Platform.Model.Model.DeviceTypes.WaterCoolDevice, "2#水冷机", ProtocolTypes.ModbusTcp, "192.168.1.12", 502, 8),
                (Platform.Model.Model.DeviceTypes.HighVoltageDevice, "1#高压电源", ProtocolTypes.Tcp, "192.168.1.21", 102, 8),
                (Platform.Model.Model.DeviceTypes.HighVoltageDevice, "2#高压电源", ProtocolTypes.Tcp, "192.168.1.22", 102, 6),
                (Platform.Model.Model.DeviceTypes.AcquisitionCardDevice, "1#采集卡", ProtocolTypes.OpcUa, "192.168.1.31", 4840, 10),
                (Platform.Model.Model.DeviceTypes.InverterVoltage, "1#变频器", ProtocolTypes.SerialPort, "COM3", null, 4),
                (Platform.Model.Model.DeviceTypes.CanBusCardDevice, "1#CAN卡", ProtocolTypes.CanBus, "通道0", null, 4),
                (Platform.Model.Model.DeviceTypes.RackDevice, "1#台架", ProtocolTypes.Tcp, "192.168.1.41", 9000, 3),
            };

            var devices = new List<Device>();
            foreach (var seed in seeds)
            {
                var device = new Device
                {
                    Name = seed.Name,
                    DeviceType = seed.Type,
                    ProtocolType = seed.Protocol,
                    IpAddress = seed.Ip,
                    Port = seed.Port,
                    CreateUser = "seed",
                };

                for (var i = 0; i < seed.Count && i < Templates.Length; i++)
                {
                    var template = Templates[i];
                    device.Signals.Add(new DeviceSignal
                    {
                        DeviceId = device.Id,
                        Code = template.Code,
                        Name = template.Name,
                        GroupName = template.Group,
                        DataType = template.DataType,
                        Address = FormatSignalAddress(seed.Protocol, i, template.Code),
                        Unit = template.Unit,
                        RangeText = template.Range,
                        AlarmRange = template.AlarmRange,
                        Sampling = template.Sampling,
                        Access = template.Access,
                        IsEnabled = true,
                        CreateUser = "seed",
                    });
                }

                devices.Add(device);
            }

            await _deviceRepository.AddRangeAsync(devices);
        }

        private static string FormatSignalAddress(ProtocolTypes protocol, int index, string code) => protocol switch
        {
            ProtocolTypes.OpcUa => $"ns=2;s=DAQ.{code}",
            ProtocolTypes.CanBus => $"0x{index * 2:X2}",
            ProtocolTypes.SerialPort => $"{40001 + index * 2}",
            ProtocolTypes.ModbusTcp or ProtocolTypes.ModbusUdp => $"{40001 + index * 2}·2",
            _ => $"DB1.DBD{index * 4}",
        };

        private void HandleSignalEnabledChanged(SignalRowModel row)
        {
            _dirtyRows.Add(row);
            UnsavedCount = _dirtyRows.Count;

            var device = _allDevices.FirstOrDefault(d => d.Id == row.DeviceId);
            if (device != null)
                RefreshCounts(device);
        }

        #endregion 示例数据（仅在 device 表为空时写入一次）
    }
}