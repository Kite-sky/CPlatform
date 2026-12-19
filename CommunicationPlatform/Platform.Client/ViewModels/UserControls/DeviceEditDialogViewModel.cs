using Platform.Client.Models.Entity;
using Platform.Model.Model;
using Platform.Shared.Util;
using PropertyChanged;
using System.Collections.ObjectModel;

namespace Platform.Client.ViewModels.UserControls
{
    /// <summary>
    /// 设备编辑弹窗：字段先编辑在弹窗自身，点「保存」才写回设备对象，取消 / Esc 都不会污染表格；
    /// 写回的设备由页面「保存」统一提交数据库（与 SignalEditDialog 行为一致）。
    /// 通过 Prism IDialogAware 接收 device / isNew 参数。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class DeviceEditDialogViewModel : BindableBase, IDialogAware
    {
        private DeviceRow? _source;
        private bool _isNew;

        // 打开时的快照：用于判断「有未保存修改」以及放弃确认
        private (string Name, DeviceTypes DeviceType, ProtocolTypes ProtocolType,
            string IpAddress, string Port, string Comments) _snapshot;

        private string _errorMessage = string.Empty;

        public DialogCloseListener RequestClose { get; }

        public DeviceEditDialogViewModel()
        {
            SaveCommand = new DelegateCommand(SaveCmd);
            RequestCloseCommand = new DelegateCommand(RequestCloseCmd);
            DiscardCommand = new DelegateCommand(Close);
            KeepEditingCommand = new DelegateCommand(() => IsConfirmingDiscard = false);
        }

        public void OnDialogOpened(IDialogParameters parameters)
        {
            _source = parameters.GetValue<DeviceRow>("device")
                ?? throw new InvalidOperationException("设备编辑弹窗缺少 device 参数");
            _isNew = parameters.GetValue<bool>("isNew");

            Name = _source.Name ?? string.Empty;
            DeviceType = _source.DeviceType;
            ProtocolType = _source.ProtocolType;
            IpAddress = _source.IpAddress ?? string.Empty;
            PortText = _source.Port?.ToString() ?? string.Empty;
            Comments = _source.Comments ?? string.Empty;
            IsConfirmingDiscard = false;
            ErrorMessage = string.Empty;

            _snapshot = TakeSnapshot();
        }

        public bool CanCloseDialog() => true;

        public void OnDialogClosed()
        {
        }

        #region 表单字段

        public string Name { get; set; } = string.Empty;

        public DeviceTypes DeviceType { get; set; }

        public ProtocolTypes ProtocolType { get; set; }

        public string IpAddress { get; set; } = string.Empty;

        public string PortText { get; set; } = string.Empty;

        public string Comments { get; set; } = string.Empty;

        public ObservableCollection<EnumItem> DeviceTypeItems { get; } =
            new(EnumHelper.GetEnumItems<DeviceTypes>());

        public ObservableCollection<EnumItem> ProtocolTypeItems { get; } =
            new(EnumHelper.GetEnumItems<ProtocolTypes>());

        #endregion 表单字段

        #region 状态

        public string Title => _isNew ? "新增设备" : "编辑设备";

        public string ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        [DependsOn(nameof(ErrorMessage))]
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        public bool IsConfirmingDiscard { get; private set; }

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
            // 有改动先给一次挽回机会，避免误点关闭丢掉编辑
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
            if (string.IsNullOrWhiteSpace(Name))
                return "设备名称不能为空";
            if (Name.Trim().Length > 20)
                return "设备名称最长 20 个字符";

            if (!string.IsNullOrWhiteSpace(PortText) && !ushort.TryParse(PortText.Trim(), out _))
                return "端口号需为 0~65535 的整数";

            // 串口 / CAN 用通道号或 COM 口，其余网络协议必须有 IP 地址
            if (ProtocolType != ProtocolTypes.SerialPort
                && ProtocolType != ProtocolTypes.CanBus
                && string.IsNullOrWhiteSpace(IpAddress))
                return $"{EnumHelper.GetDescription(ProtocolType)} 协议需要填写 IP 地址";

            return null;
        }

        private void Apply()
        {
            if (_source is null)
                return;

            _source.Name = Name.Trim();
            _source.DeviceType = DeviceType;
            _source.ProtocolType = ProtocolType;
            _source.IpAddress = string.IsNullOrWhiteSpace(IpAddress) ? string.Empty : IpAddress.Trim();
            _source.Port = ushort.TryParse(PortText?.Trim(), out var port) ? port : null;
            _source.Comments = string.IsNullOrWhiteSpace(Comments) ? string.Empty : Comments.Trim();
            // 写回实体：属性变更已通过 INPC 刷新表格，实体用于随后「保存」提交数据库
            _source.ApplyToEntity();
        }

        private bool IsDirty => TakeSnapshot() != _snapshot;

        private (string, DeviceTypes, ProtocolTypes, string, string, string) TakeSnapshot() =>
            (Name, DeviceType, ProtocolType, IpAddress, PortText, Comments);
    }
}
