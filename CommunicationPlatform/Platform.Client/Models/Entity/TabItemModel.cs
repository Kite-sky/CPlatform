using PropertyChanged;

namespace Platform.Client.Models.Entity
{
    /// <summary>
    /// 多标签工作区中的一个标签页。
    /// View 持有解析后的页面实例，切换标签时复用同一实例以保留页面状态。
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class TabItemModel : BindableBase
    {
        /// <summary>标签显示标题（对应菜单 Header）</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>标签图标（MaterialDesign PackIcon Kind）</summary>
        public string Icon { get; set; } = string.Empty;

        /// <summary>页面导航键（View 注册名）</summary>
        public string NavigatePath { get; set; } = string.Empty;

        /// <summary>解析后的页面视图实例</summary>
        public object? View { get; set; }

        /// <summary>是否允许关闭（首页等固定标签为 false）</summary>
        public bool IsClosable { get; set; } = true;
    }
}
