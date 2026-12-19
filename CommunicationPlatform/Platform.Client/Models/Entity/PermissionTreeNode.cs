using PropertyChanged;
using System.Collections.ObjectModel;

namespace Platform.Client.Models.Entity
{
    /// <summary>
    /// 权限树的可交互节点：三态复选框（勾选 / 未选 / 半选）。
    /// 单一事实来源是 <see cref="PermissionEditDialogViewModel"/> 的选中码集合；
    /// 节点状态由其派生，用户点击后通知 VM 修改集合并重建所有节点状态。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class PermissionTreeNode : BindableBase
    {
        public string Label { get; init; } = string.Empty;

        /// <summary>null = 纯分组节点，状态由子节点聚合</summary>
        public string? Code { get; init; }

        public ObservableCollection<PermissionTreeNode> Children { get; } = new();

        public bool IsExpanded { get; set; } = true;

        private bool? _isChecked;

        public bool? IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked == value)
                    return;
                _isChecked = value;
                RaisePropertyChanged();
                if (!_suppress)
                    Changed?.Invoke(this);
            }
        }

        private bool _suppress;

        /// <summary>节点被用户点击时触发（VM 负责更新选中集合并重建状态）</summary>
        public Action<PermissionTreeNode>? Changed { get; set; }

        /// <summary>静默写入状态（由 VM 重建时调用，不触发 Changed 回调）</summary>
        public void SetSilent(bool? value)
        {
            _suppress = true;
            IsChecked = value;
            _suppress = false;
        }
    }
}
