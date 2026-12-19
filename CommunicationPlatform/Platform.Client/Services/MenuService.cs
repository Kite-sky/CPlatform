using Platform.Client.Models.Entity;
using Platform.Client.Services.IServices;
using System.Collections.ObjectModel;

namespace Platform.Client.Services
{
    public class MenuService : IMenuService
    {
        private readonly ObservableCollection<MenuItemModel> _mainMenuItems;
        private readonly IEventAggregator _eventAggregator;

        public ObservableCollection<MenuItemModel> MainMenuItems => _mainMenuItems;

        public MenuService(IEventAggregator eventAggregator)
        {
            _eventAggregator = eventAggregator;
            _mainMenuItems = new ObservableCollection<MenuItemModel>();
            InitializeSystemMenus();
        }

        public void RegisterModuleMenu(string moduleName, MenuItemModel menuItem)
        {
            if ((menuItem == null) || string.IsNullOrEmpty(moduleName))
                return;
            menuItem.ModuleName = moduleName;
            // 查找模块菜单组
            var moduleMenu = _mainMenuItems.FirstOrDefault(m => m.Header == moduleName);
            if (moduleMenu == null)
            {
                // 创建模块顶级菜单（作为折叠菜单）
                moduleMenu = new MenuItemModel
                {
                    Header = moduleName,
                    Icon = "FolderOutline",
                    ModuleName = moduleName,
                    Children = new ObservableCollection<MenuItemModel> { menuItem }
                };
                _mainMenuItems.Add(moduleMenu);
            }
            else
            {
                // 添加到现有模块菜单的子菜单
                moduleMenu?.Children?.Add(menuItem);
            }
            _eventAggregator.GetEvent<MenuChangedEvent>()
                .Publish(new MenuChangedPayload { Action = MenuAction.Added, MenuItem = menuItem });
        }

        public void RemoveMenuItem(string header)
        {
            var menuItem = _mainMenuItems.FirstOrDefault(m => m.Header == header);
            if (menuItem != null)
            {
                _mainMenuItems.Remove(menuItem);
                _eventAggregator.GetEvent<MenuChangedEvent>()
                    .Publish(new MenuChangedPayload { Action = MenuAction.Removed, MenuItem = menuItem });
            }
        }

        public void AddMenuItem(MenuItemModel menuItem)
        {
            if (menuItem == null)
                return;

            if (_mainMenuItems.Any(m => m.Header == menuItem.Header))
            {
                return;
            }

            _mainMenuItems.Add(menuItem);

            // 发布菜单变更事件
            _eventAggregator.GetEvent<MenuChangedEvent>()
                .Publish(new MenuChangedPayload { Action = MenuAction.Added, MenuItem = menuItem });
        }

        public void InitializeSystemMenus()
        {
            ClearAll();

            // 系统默认菜单
            AddMenuItem(new MenuItemModel { Header = "首页", Icon = "HomeOutline", NavigatePath = "Dashboard", Permission = "dashboard:view" });

            AddMenuItem(new MenuItemModel { Header = "实时监控", Icon = "ChartTimelineVariant", NavigatePath = "Monitor", Permission = "data:realtime" });

            // 设备管理：父菜单只展开子菜单，具体页面由子项导航
            AddMenuItem(new MenuItemModel
            {
                Header = "设备管理",
                Icon = "Devices",
                Permission = "device:manage",
                Children = new ObservableCollection<MenuItemModel> {
                    new MenuItemModel { Header = "设备类型", Icon = "ShapeOutline", NavigatePath = "DeviceType", Permission = "device:manage" },
                    new MenuItemModel { Header = "所有设备", Icon = "FormatListBulleted", NavigatePath = "DevicesManager", Permission = "device:manage" }
                }
            });

            AddMenuItem(new MenuItemModel
            {
                Header = "信号管理",
                Icon = "TuneVariant",
                Permission = "signal:manage",
                Children = new ObservableCollection<MenuItemModel> {
                    new MenuItemModel { Header = "信号分组", Icon = "ShapeOutline", NavigatePath = "SignalGroup", Permission = "signal:manage" },
                    new MenuItemModel { Header = "所有信号", Icon = "FormatListBulleted", NavigatePath = "SignalConfig", Permission = "signal:manage" }
                }
            });

            AddMenuItem(new MenuItemModel
            {
                Header = "系统设置",
                Icon = "Cog",
                Permission = "system:manage",
                Children = new ObservableCollection<MenuItemModel> {
                    new MenuItemModel { Header = "用户管理", Icon = "AccountMultiple", NavigatePath = "UserManager", Permission = "user:manage" },
                    new MenuItemModel { Header = "角色管理", Icon = "ShieldAccount", NavigatePath = "RoleManager", Permission = "system:manage" }
                }
            });
        }

        public void ClearAll()
        {
            _mainMenuItems.Clear();
        }
    }

    #region 菜单事件定义

    public enum MenuAction
    {
        Added,
        Removed,
        Updated
    }

    public class MenuChangedPayload
    {
        public MenuAction Action { get; set; }

        public MenuItemModel? MenuItem { get; set; }
    }

    public class MenuChangedEvent : PubSubEvent<MenuChangedPayload>
    {
    }

    #endregion 菜单事件定义
}