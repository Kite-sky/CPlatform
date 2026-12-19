using Platform.Client.Models.Entity;
using PropertyChanged;
using System.Collections.ObjectModel;

namespace Platform.Client.ViewModels.UserControls
{
    /// <summary>
    /// 编辑权限弹窗：渲染三态复选框菜单树（与方案 A 一致，父子节点共用权限码、同进同退）。
    /// 单一事实来源是 <see cref="_selected"/> 权限码集合：节点状态由集合派生，
    /// 用户点击后修改集合并重建全部节点状态。点确定写回角色行的 Permissions。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class PermissionEditDialogViewModel : BindableBase, IDialogAware
    {
        private RoleRow? _source;

        /// <summary>当前选中的权限码（单一事实来源）</summary>
        private readonly HashSet<string> _selected = new(StringComparer.Ordinal);

        public PermissionEditDialogViewModel()
        {
            SaveCommand = new DelegateCommand(SaveCmd);
            RequestCloseCommand = new DelegateCommand(Close);
            ExpandAllCommand = new DelegateCommand(() => SetExpanded(true));
            CollapseAllCommand = new DelegateCommand(() => SetExpanded(false));
            SelectAllCommand = new DelegateCommand(() => SetAll(true));
            ClearAllCommand = new DelegateCommand(() => SetAll(false));
        }

        public DialogCloseListener RequestClose { get; }

        #region 状态

        public string RoleName { get; private set; } = string.Empty;

        [DependsOn(nameof(RoleName))]
        public string Title => $"编辑权限 - {RoleName}";

        public ObservableCollection<PermissionTreeNode> Nodes { get; } = new();

        public int SelectedCount { get; private set; }

        [DependsOn(nameof(SelectedCount))]
        public string SelectedText => $"已选 {SelectedCount} 项权限";

        #endregion 状态

        #region 命令

        public DelegateCommand SaveCommand { get; }
        public DelegateCommand RequestCloseCommand { get; }
        public DelegateCommand ExpandAllCommand { get; }
        public DelegateCommand CollapseAllCommand { get; }
        public DelegateCommand SelectAllCommand { get; }
        public DelegateCommand ClearAllCommand { get; }

        #endregion 命令

        public void OnDialogOpened(IDialogParameters parameters)
        {
            _source = parameters.GetValue<RoleRow?>("role")
                ?? throw new InvalidOperationException("权限弹窗缺少 role 参数");

            RoleName = _source.Name;
            _selected.Clear();
            foreach (var code in PermissionCatalog.Deserialize(_source.Permissions))
                _selected.Add(code);

            Nodes.Clear();
            var def = PermissionCatalog.BuildTree();
            foreach (var child in def.Children)
                Nodes.Add(CreateNode(child));

            RebuildAll();
            RaisePropertyChanged(nameof(Title));
        }

        public bool CanCloseDialog() => true;

        public void OnDialogClosed()
        {
        }

        private PermissionTreeNode CreateNode(PermissionNode def)
        {
            var node = new PermissionTreeNode
            {
                Label = def.Label,
                Code = def.Code,
                Changed = OnNodeChanged,
            };
            foreach (var child in def.Children)
                node.Children.Add(CreateNode(child));
            return node;
        }

        /// <summary>节点被用户点击：把该节点子树的全部权限码加入或移除集合，然后重建</summary>
        private void OnNodeChanged(PermissionTreeNode node)
        {
            var codes = new HashSet<string>(StringComparer.Ordinal);
            CollectCodes(node, codes);

            if (node.IsChecked == true)
            {
                foreach (var c in codes)
                    _selected.Add(c);
            }
            else
            {
                foreach (var c in codes)
                    _selected.Remove(c);
            }

            RebuildAll();
        }

        private static void CollectCodes(PermissionTreeNode node, HashSet<string> set)
        {
            if (node.Code != null)
                set.Add(node.Code);
            foreach (var child in node.Children)
                CollectCodes(child, set);
        }

        /// <summary>按当前 <see cref="_selected"/> 重建所有节点的三态显示</summary>
        private void RebuildAll()
        {
            foreach (var root in Nodes)
                RebuildNode(root);
            SelectedCount = _selected.Count;
        }

        private bool? RebuildNode(PermissionTreeNode node)
        {
            bool? state;
            if (node.Code != null)
            {
                state = _selected.Contains(node.Code);
            }
            else
            {
                var anyTrue = false;
                var anyFalse = false;
                foreach (var child in node.Children)
                {
                    var cs = RebuildNode(child);
                    if (cs == true) anyTrue = true;
                    else if (cs == false) anyFalse = true;
                }

                state = (anyTrue, anyFalse) switch
                {
                    (true, true) => null,
                    (true, false) => true,
                    _ => false,
                };
            }

            node.SetSilent(state);
            return state;
        }

        private void SetAll(bool check)
        {
            _selected.Clear();
            if (check)
                foreach (var code in PermissionCatalog.All)
                    _selected.Add(code);
            RebuildAll();
        }

        private void SetExpanded(bool expanded)
        {
            foreach (var root in Nodes)
                SetExpandedRecursive(root, expanded);
        }

        private static void SetExpandedRecursive(PermissionTreeNode node, bool expanded)
        {
            node.IsExpanded = expanded;
            foreach (var child in node.Children)
                SetExpandedRecursive(child, expanded);
        }

        private void SaveCmd()
        {
            if (_source is null)
                return;

            _source.Permissions = PermissionCatalog.Serialize(_selected);
            RequestClose.Invoke(new DialogResult(ButtonResult.OK));
        }

        private void Close() => RequestClose.Invoke(new DialogResult(ButtonResult.Cancel));
    }
}
