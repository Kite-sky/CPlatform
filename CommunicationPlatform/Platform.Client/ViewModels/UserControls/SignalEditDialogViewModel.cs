using Platform.Client.Models.Entity;
using PropertyChanged;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;

namespace Platform.Client.ViewModels.UserControls
{
    /// <summary>
    /// 编辑信号弹窗：字段先编辑在弹窗自己身上，点「保存」才写回信号行， 因此取消 / Esc 都不会污染表格数据；写回的行由页面「保存」统一提交数据库。 通过 Prism
    /// IDialogAware 接收 device / row 参数，并用 DialogResult 回传结果。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class SignalEditDialogViewModel : BindableBase, IDialogAware
    {
        private static readonly Regex CodePattern = new("^[A-Za-z][A-Za-z0-9_]{0,31}$");
        private static readonly Regex RangePattern = new(@"^\s*(\d+(?:\.\d+)?)\s*[~～-]\s*(\d+(?:\.\d+)?)\s*$");

        private SignalRowModel? _source;
        private DeviceNode? _device;

        // 打开时的快照：用于判断「有未保存修改」以及放弃确认
        private (string Code, string Name, string Group, string DataType, string Address,
            string Unit, string Range, string AlarmRange, string Sampling, bool ReadWrite, bool Enabled,
            string Note) _snapshot;

        private string _errorMessage = string.Empty;

        public DialogCloseListener RequestClose { get; }

        public SignalEditDialogViewModel()
        {
            SaveCommand = new DelegateCommand(SaveCmd);
            RequestCloseCommand = new DelegateCommand(RequestCloseCmd);
            DiscardCommand = new DelegateCommand(Close);
            KeepEditingCommand = new DelegateCommand(() => IsConfirmingDiscard = false);
        }

        public void OnDialogOpened(IDialogParameters parameters)
        {
            _device = parameters.GetValue<DeviceNode?>("device");
            _source = parameters.GetValue<SignalRowModel>("row")
                ?? throw new InvalidOperationException("信号编辑弹窗缺少 row 参数");

            Code = _source.Code;
            Name = _source.Name;
            Group = _source.Group;
            DataType = _source.DataType;
            Address = _source.Address;
            Unit = _source.Unit;
            Range = _source.Range;
            AlarmRange = _source.AlarmRange;
            Sampling = _source.Sampling;
            IsReadWrite = _source.Access == "RW";
            IsEnabled = _source.IsEnabled;
            Note = _source.Note;
            IsConfirmingDiscard = false;
            ErrorMessage = string.Empty;

            Groups.Clear();
            // 分组下拉优先用「信号分组」字典；字典为空（尚未维护）时退回设备已有分组
            var dictionaryGroups = parameters.GetValue<List<string>?>("groups");
            var source = dictionaryGroups is { Count: > 0 }
                ? dictionaryGroups
                : (_device?.Signals.Select(s => s.Group)?.ToList() ?? new List<string>());
            foreach (var group in source
                .Where(g => !string.IsNullOrWhiteSpace(g))
                .Distinct())
            {
                Groups.Add(group);
            }
            if (!string.IsNullOrWhiteSpace(_source.Group) && !Groups.Contains(_source.Group))
                Groups.Insert(0, _source.Group);

            _snapshot = TakeSnapshot();
        }

        public bool CanCloseDialog() => true;

        public void OnDialogClosed()
        {
        }

        #region 表单字段

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Group { get; set; } = string.Empty;

        public string DataType { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string Unit { get; set; } = string.Empty;

        public string Range { get; set; } = string.Empty;

        public string AlarmRange { get; set; } = string.Empty;

        public string Sampling { get; set; } = string.Empty;

        /// <summary>
        /// 读写权限：true=RW，false=R（界面用两段式单选）
        /// </summary>
        public bool IsReadWrite { get; set; }

        /// <summary>
        /// R 段单选的镜像属性，供 RadioButton 双向绑定
        /// </summary>
        [DependsOn(nameof(IsReadWrite))]
        public bool IsReadOnly
        {
            get => !IsReadWrite;
            set => IsReadWrite = !value;
        }

        public bool IsEnabled { get; set; }

        public string Note { get; set; } = string.Empty;

        public ObservableCollection<string> Groups { get; } = new();

        public IReadOnlyList<string> DataTypes { get; } = new[] { "Float", "Int16", "Int32", "Bool", "String" };

        public IReadOnlyList<string> Samplings { get; } = new[] { "500ms", "1000ms", "2000ms", "5000ms", "10000ms" };

        #endregion 表单字段

        #region 状态

        public string DeviceContext => _device is null
            ? "设备信号维护"
            : $"{_device.TypeName} · {_device.Name} / 设备信号维护";

        public string ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        [DependsOn(nameof(ErrorMessage))]
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        public bool IsConfirmingDiscard { get; private set; }

        [DependsOn(nameof(IsEnabled))]
        public string EnabledText => IsEnabled ? "已启用" : "已停用";

        #endregion 状态

        #region 命令

        public DelegateCommand SaveCommand { get; }
        public DelegateCommand RequestCloseCommand { get; }
        public DelegateCommand DiscardCommand { get; }
        public DelegateCommand KeepEditingCommand { get; }

        #endregion 命令

        private void SaveCmd()
        {
            if (_source is null)
                return;

            var error = Validate();
            if (error != null)
            {
                ErrorMessage = error;
                return;
            }

            Apply();
            RequestClose.Invoke(new DialogResult(ButtonResult.OK));
        }

        private void RequestCloseCmd()
        {
            // 有改动先给一次挽回机会，避免误点关闭丢掉整页编辑
            if (IsDirty)
            {
                IsConfirmingDiscard = true;
                return;
            }

            Close();
        }

        private void Close() => RequestClose.Invoke(new DialogResult(ButtonResult.Cancel));

        private string? Validate()
        {
            var code = Code.Trim();
            if (code.Length == 0)
                return "信号编码不能为空";
            if (!CodePattern.IsMatch(code))
                return "信号编码需以字母开头，只含字母、数字、下划线，最长 32 位";
            if (_device?.Signals.Any(s => !ReferenceEquals(s, _source)
                    && string.Equals(s.Code, code, StringComparison.OrdinalIgnoreCase)) == true)
                return $"信号编码 {code} 已存在，请换一个";

            if (string.IsNullOrWhiteSpace(Name))
                return "信号名称不能为空";
            if (string.IsNullOrWhiteSpace(Address))
                return "寄存器地址不能为空";

            var hasRange = TryParseRange(Range, out var rangeMin, out var rangeMax);
            if (!IsEmptyRange(Range) && !hasRange)
                return "量程格式应为 最小值~最大值，例如 0~60";
            if (hasRange && rangeMin >= rangeMax)
                return "量程下限必须小于上限";

            if (!IsEmptyRange(AlarmRange))
            {
                if (!TryParseRange(AlarmRange, out var alarmMin, out var alarmMax))
                    return "报警范围格式应为 最小值~最大值，例如 20~40";
                if (alarmMin >= alarmMax)
                    return "报警范围下限必须小于上限";
                if (hasRange && (alarmMin < rangeMin || alarmMax > rangeMax))
                    return "报警范围需要落在量程范围内";
            }

            return null;
        }

        private void Apply()
        {
            if (_source is null)
                return;

            _source.Code = Code.Trim();
            _source.Name = Name.Trim();
            _source.Group = Group;
            _source.DataType = DataType;
            _source.Address = Address.Trim();
            _source.Unit = Unit.Trim();
            _source.Range = Range.Trim();
            _source.AlarmRange = AlarmRange.Trim();
            _source.Sampling = Sampling;
            _source.Access = IsReadWrite ? "RW" : "R";
            _source.Note = Note;

            // IsEnabled 的 setter 会触发未保存计数，只在真的变化时赋值
            if (_source.IsEnabled != IsEnabled)
                _source.IsEnabled = IsEnabled;
        }

        private bool IsDirty => TakeSnapshot() != _snapshot;

        private (string, string, string, string, string, string, string, string, string, bool, bool, string) TakeSnapshot() =>
            (Code, Name, Group, DataType, Address, Unit, Range, AlarmRange, Sampling, IsReadWrite, IsEnabled, Note);

        private static bool IsEmptyRange(string? text) =>
            string.IsNullOrWhiteSpace(text) || text.Trim() is "—" or "-";

        private static bool TryParseRange(string? text, out double min, out double max)
        {
            min = max = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var match = RangePattern.Match(text);
            if (!match.Success)
                return false;

            min = double.Parse(match.Groups[1].Value);
            max = double.Parse(match.Groups[2].Value);
            return true;
        }
    }
}