using Platform.Client.Models.Entity;
using PropertyChanged;
using System.Text.RegularExpressions;

namespace Platform.Client.ViewModels.UserControls
{
    /// <summary>
    /// 信号分组添加 / 编辑弹窗：字段先编辑在弹窗自己身上，点「保存」才写回列表里的行，取消或关闭不会污染数据；
    /// 写回的行由页面工具栏「保存」统一提交数据库（与设备类型弹窗一致）。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class SignalGroupEditDialogViewModel : BindableBase, IDialogAware
    {
        private static readonly Regex CodePattern = new("^[a-z][a-z0-9_]{0,31}$");

        private SignalGroupRow? _source;

        // 已有分组快照（数据库 + 界面未保存行），用于编码 / 名称查重
        private readonly List<SignalGroupRow> _existing = new();

        private string _errorMessage = string.Empty;

        public SignalGroupEditDialogViewModel()
        {
            SaveCommand = new DelegateCommand(SaveCmd);
            RequestCloseCommand = new DelegateCommand(Close);
        }

        public DialogCloseListener RequestClose { get; }

        #region 表单字段

        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [DependsOn(nameof(Description))]
        public int DescriptionLength => Description?.Length ?? 0;

        #endregion 表单字段

        #region 状态

        public bool IsEdit { get; private set; }

        [DependsOn(nameof(IsEdit))]
        public string Title => IsEdit ? "编辑信号分组" : "添加信号分组";

        [DependsOn(nameof(IsEdit))]
        public string Subtitle => IsEdit
            ? "修改后的分组信息会先写回列表，点击工具栏「保存」后统一入库。"
            : "新分组会先加入列表，点击工具栏「保存」后统一入库。";

        public string ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        [DependsOn(nameof(ErrorMessage))]
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        #endregion 状态

        #region 命令

        public DelegateCommand SaveCommand { get; }

        public DelegateCommand RequestCloseCommand { get; }

        #endregion 命令

        public void OnDialogOpened(IDialogParameters parameters)
        {
            _source = parameters.GetValue<SignalGroupRow?>("signalGroup")
                ?? throw new InvalidOperationException("信号分组弹窗缺少 signalGroup 参数");
            IsEdit = parameters.GetValue<bool>("isEdit");

            _existing.Clear();
            var existing = parameters.GetValue<List<SignalGroupRow>?>("existingGroups");
            if (existing != null)
                _existing.AddRange(existing);

            Name = _source.Name;
            Code = _source.Code;
            Description = _source.Description;
            ErrorMessage = string.Empty;
            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(Subtitle));
        }

        public bool CanCloseDialog() => true;

        public void OnDialogClosed()
        {
        }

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

        private void Close() => RequestClose.Invoke(new DialogResult(ButtonResult.Cancel));

        /// <summary>
        /// 校验通过后把弹窗字段写回行；真正入库由页面工具栏「保存」完成
        /// </summary>
        private void Apply()
        {
            if (_source is null)
                return;

            _source.Name = Name.Trim();
            _source.Code = Code.Trim().ToLowerInvariant();
            _source.Description = Description?.Trim() ?? string.Empty;
        }

        private string? Validate()
        {
            var name = Name?.Trim() ?? string.Empty;
            if (name.Length == 0)
                return "分组名称不能为空";
            if (name.Length > 50)
                return "分组名称最长 50 个字符";

            var code = Code?.Trim().ToLowerInvariant() ?? string.Empty;
            if (code.Length == 0)
                return "分组编码不能为空";
            if (!CodePattern.IsMatch(code))
                return "分组编码需以小写字母开头，只含小写字母、数字和下划线，最长 32 位";

            if (DescriptionLength > 255)
                return "描述最长 255 个字符";

            if (_existing.Any(g => string.Equals(g.Code, code, StringComparison.OrdinalIgnoreCase)))
                return $"分组编码 {code} 已存在，请换一个";

            if (_existing.Any(g => string.Equals(g.Name?.Trim(), name, StringComparison.Ordinal)))
                return $"分组名称「{name}」已存在，请换一个";

            return null;
        }
    }
}
