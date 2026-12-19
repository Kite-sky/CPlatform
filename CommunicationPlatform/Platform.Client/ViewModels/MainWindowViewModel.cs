using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.Configuration;
using Platform.Client.Models.Entity;
using Platform.Client.Services;
using Platform.Client.Services.IServices;
using Platform.Model.Model;
using Platform.Model.Repository;
using Prism.Ioc;
using PropertyChanged;
using System;
using System.Collections.ObjectModel;

namespace Platform.Client.ViewModels
{
    [AddINotifyPropertyChangedInterface]
    public class MainWindowViewModel : BindableBase
    {
        /// <summary>按当前角色权限过滤后的菜单（界面上看到的菜单）</summary>
        public ObservableCollection<MenuItemModel> MenuItems { get; } = new();

        public DelegateCommand<MenuItemModel> NavigateCommand { get; }
        public DelegateCommand<TabItemModel> CloseTabCommand { get; }

        #region 标题栏登录人菜单

        public DelegateCommand ProfileCommand { get; }
        public DelegateCommand LogoutCommand { get; }

        /// <summary>全局操作提示（目前用于"个人中心"占位反馈）</summary>
        public SnackbarMessageQueue MessageQueue { get; } = new();

        /// <summary>命令要求收起登录人菜单，由主窗口关闭 Popup</summary>
        public event Action? UserMenuCloseRequested;

        /// <summary>退出登录请求：会话和工作区已清理，由主窗口负责切回登录窗</summary>
        public event Action? LogoutRequested;

        #endregion

        /// <summary>已打开的标签页集合</summary>
        public ObservableCollection<TabItemModel> Tabs { get; set; } = new();

        /// <summary>当前选中的标签页</summary>
        public TabItemModel? SelectedTab { get; set; }

        /// <summary>标题栏显示的当前登录人：角色 · 账号；未登录时为 null（整块隐藏）</summary>
        public string? CurrentUserDisplay { get; private set; }

        public IMenuService MenuService { get; private set; }

        //private readonly AppSetting _appSetting;
        private readonly IConfiguration _configuration;

        //private readonly DispatcherTimer _configTimer;
        private readonly IRepositoryBase<Device> _repository;

        // 容器提供者：用于按导航键解析页面视图实例
        private readonly IContainerProvider _container;

        public MainWindowViewModel(IMenuService menuService, IConfiguration configuration, IRepositoryBase<Device> repository, IContainerProvider container)
        {
            MenuService = menuService;
            _configuration = configuration;
            _repository = repository;
            _container = container;

            NavigateCommand = new DelegateCommand<MenuItemModel>(OnNavigate);
            CloseTabCommand = new DelegateCommand<TabItemModel>(OnCloseTab);
            ProfileCommand = new DelegateCommand(OnProfile);
            LogoutCommand = new DelegateCommand(OnLogout);
            // 用法2
            var v = _configuration["name"];

            // 菜单与初始页面依赖登录角色，等 MainWindow 加载后由 RefreshSession 应用
            RebuildMenu();
        }

        /// <summary>
        /// 主窗口在登录之前就已构造，这里在窗口加载时刷新一次当前登录人，
        /// 同时按角色过滤菜单并打开对应工作台。
        /// </summary>
        public void RefreshSession()
        {
            CurrentUserDisplay = AppSession.IsAuthenticated
                ? $"{AppSession.RoleName} · {AppSession.UserName}"
                : null;

            RebuildMenu();
            EnsureWorkspace();
        }

        /// <summary>
        /// 退出登录时清空工作区：关闭并释放已打开的页面，
        /// 避免换角色登录后仍看到上一个角色打开的页面。
        /// </summary>
        public void ResetWorkspace()
        {
            foreach (var tab in Tabs)
                (tab.View as IDisposable)?.Dispose();

            Tabs.Clear();
            SelectedTab = null;
            MenuItems.Clear();
            CurrentUserDisplay = null;
        }

        private void OnProfile()
        {
            UserMenuCloseRequested?.Invoke();
            // TODO: 个人中心页面尚未实现，先用提示条占位
            MessageQueue.Enqueue("个人中心暂未开放");
        }

        private void OnLogout()
        {
            UserMenuCloseRequested?.Invoke();

            // 先结束会话并清空工作区，再由主窗口切回登录窗
            AppSession.SignOut();
            ResetWorkspace();
            LogoutRequested?.Invoke();
        }

        /// <summary>按权限投影菜单：没有权限的菜单项不出现，子项全被过滤的父项整组隐藏</summary>
        private void RebuildMenu()
        {
            MenuItems.Clear();
            foreach (var item in MenuService.MainMenuItems)
            {
                if (Project(item) is { } visible)
                    MenuItems.Add(visible);
            }
        }

        private static MenuItemModel? Project(MenuItemModel item)
        {
            if (!string.IsNullOrEmpty(item.Permission) && !AppSession.HasPermission(item.Permission))
                return null;

            var hasChildren = item.Children is { Count: > 0 };
            ObservableCollection<MenuItemModel>? children = null;
            if (hasChildren)
            {
                children = new ObservableCollection<MenuItemModel>(
                    item.Children!.Select(Project).Where(c => c != null).Cast<MenuItemModel>());
                if (children.Count == 0) return null;
            }

            return new MenuItemModel
            {
                Header = item.Header,
                Icon = item.Icon,
                NavigatePath = item.NavigatePath,
                IsParent = item.IsParent || hasChildren,
                ModuleName = item.ModuleName,
                Permission = item.Permission,
                Children = children,
            };
        }

        /// <summary>
        /// 登录后打开工作台：默认进入首页；没有首页权限（如操作员）则进实时监控。
        /// </summary>
        private void EnsureWorkspace()
        {
            if (!AppSession.IsAuthenticated || Tabs.Count > 0) return;

            var preferred = AppSession.HasPermission("dashboard:view") ? "Dashboard" : "Monitor";
            var target = FindByPath(MenuService.MainMenuItems, preferred)
                ?? FindByPath(MenuService.MainMenuItems, "Dashboard")
                ?? FindByPath(MenuService.MainMenuItems, "Monitor");
            if (target != null) OpenTab(target, isClosable: false);
        }

        private static MenuItemModel? FindByPath(IEnumerable<MenuItemModel> items, string navigatePath)
        {
            foreach (var item in items)
            {
                if (item.NavigatePath == navigatePath) return item;
                if (item.Children != null && FindByPath(item.Children, navigatePath) is { } child) return child;
            }
            return null;
        }

        /// <summary>
        /// 打开（或激活）一个标签页：已存在则切换，不存在则解析视图实例后新增。
        /// </summary>
        private void OnNavigate(MenuItemModel menuItemModel)
        {
            // 父菜单只展开不导航
            if (menuItemModel == null || menuItemModel.IsParent || menuItemModel.Children != null && menuItemModel.Children.Count > 0)
                return;
            // 兜底校验：即使菜单被绕过，也不能进入无权限页面
            if (!string.IsNullOrEmpty(menuItemModel.Permission) && !AppSession.HasPermission(menuItemModel.Permission))
                return;
            OpenTab(menuItemModel, isClosable: true);
        }

        private void OpenTab(MenuItemModel menuItemModel, bool isClosable)
        {
            // 已打开则直接激活
            var existing = Tabs.FirstOrDefault(t => t.NavigatePath == menuItemModel.NavigatePath);
            if (existing != null)
            {
                SelectedTab = existing;
                return;
            }

            object view;
            try
            {
                // 按导航键解析已注册的页面视图（RegisterForNavigation 注册为 object + 名称）
                view = _container.Resolve<object>(menuItemModel.NavigatePath);
            }
            catch
            {
                return;
            }

            var tab = new TabItemModel
            {
                Title = menuItemModel.Header,
                Icon = menuItemModel.Icon,
                NavigatePath = menuItemModel.NavigatePath,
                View = view,
                IsClosable = isClosable
            };
            Tabs.Add(tab);
            SelectedTab = tab;
        }

        /// <summary>关闭一个标签页；若关闭的是当前页，则激活相邻标签</summary>
        private void OnCloseTab(TabItemModel? tab)
        {
            if (tab == null || !tab.IsClosable) return;

            var index = Tabs.IndexOf(tab);
            var wasSelected = ReferenceEquals(SelectedTab, tab);
            Tabs.Remove(tab);

            if (wasSelected && Tabs.Count > 0)
            {
                var newIndex = Math.Min(index, Tabs.Count - 1);
                SelectedTab = Tabs[newIndex];
            }

            (tab.View as IDisposable)?.Dispose();
        }
    }
}