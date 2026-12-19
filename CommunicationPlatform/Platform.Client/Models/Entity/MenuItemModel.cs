using PropertyChanged;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Platform.Client.Models.Entity
{
    [AddINotifyPropertyChangedInterface]
    public class MenuItemModel : BindableBase
    {
        public string Header { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string NavigatePath { get; set; } = string.Empty;
        public bool IsParent { get; set; }
        public ObservableCollection<MenuItemModel>? Children { get; set; }
        public string ModuleName { get; set; } = string.Empty;

        /// <summary>访问该菜单所需的权限码；为空表示所有已登录用户可见</summary>
        public string Permission { get; set; } = string.Empty;
    }
}