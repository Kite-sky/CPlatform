using Microsoft.EntityFrameworkCore;
using Platform.Client.Configuration;
using Platform.Client.Services;
using Platform.Client.Services.IServices;
using Platform.Client.ViewModels;
using Platform.Client.ViewModels.UserControls;
using Platform.Client.Views;
using Platform.Client.Views.UserControls;
using Platform.Core.Logger;
using Platform.Model.Model;
using Platform.Model.Repository;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace Platform.Client
{
    public partial class App : PrismApplication
    {
        protected override void ConfigureViewModelLocator()
        {
            base.ConfigureViewModelLocator();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            // 中文日期显示习惯：年月日格式
            AppCulture.Apply();
            // 初始化配置管理器（首次调用会自动创建配置文件）
            AppSettingManager.Initialize();
            base.OnStartup(e);
        }

        protected override Window CreateShell()
        {
            return Container.Resolve<MainWindow>();
        }

        // 注入依赖服务
        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            // 注册应用程序配置到 Prism 容器（对象的方式，不支持热加载）
            containerRegistry.RegisterInstance(AppSettingManager.AppSetting);
            containerRegistry.RegisterInstance(AppSettingManager.Configuration);
            // 注册数据库上下文（WPF 桌面应用使用单例模式）
            // 1. 注册 Options（工厂委托）
            containerRegistry.Register<DbContextOptions<PlatformDbContext>>(sp =>
            {
                var connStr = AppSettingManager.AppSetting.Database.ConnectionString;
                var provider = AppSettingManager.AppSetting.Database.Provider.ToLower();
                try
                {
                    var optionsBuilder = new DbContextOptionsBuilder<PlatformDbContext>()
                                        .LogTo(log => Debug.WriteLine(log),
                                        Microsoft.Extensions.Logging.LogLevel.Information);
                    switch (provider)
                    {
                        case "mysql":
                            optionsBuilder.UseMySql(connStr, ServerVersion.AutoDetect(connStr));
                            break;

                        case "sqlserver":
                            //optionsBuilder.UseSqlServer(connStr);
                            break;

                        case "sqlite":
                            //optionsBuilder.UseSqlite(connStr);
                            break;

                        default:
                            optionsBuilder.UseMySql(connStr, ServerVersion.AutoDetect(connStr));
                            break;
                    }
                    return optionsBuilder.Options;
                }
                catch (Exception ex)
                {
                    // 不要返回一个没有任何 provider 的空 options：那样要等到 PlatformDbContext
                    // 构造函数里执行 Database.EnsureCreated() 才会抛 “No database provider has been
                    // configured…”，再被 Prism 包装成 ContainerResolutionException，表现为启动即闪退、
                    // 登录窗口根本不出现。这里直接把真实原因抛出去，日志和调试器都能看到。
                    LoggerFactory.LogError("数据库连接失败：{0}", ex.Message);
                    throw new InvalidOperationException(
                        $"数据库连接失败，请检查 AppSettings.json 中的 database.connectionString：{ex.Message}",
                        ex);
                }
            });

            // 2. 注册 DbContext（默认 Transient：每次注入都是新实例）
            containerRegistry.Register<PlatformDbContext>();

            // 注册仓储
            containerRegistry.RegisterSingleton<IRepositoryBase<Device>, DeviceRepository>();
            // 设备类型字典：与设备分离，弹窗保存后即时入库
            containerRegistry.Register<IRepositoryBase<Platform.Model.Model.DeviceType>, DeviceTypeRepository>();
            // 信号分组字典：供信号分组页维护
            containerRegistry.Register<IRepositoryBase<Platform.Model.Model.SignalGroup>, SignalGroupRepository>();
            // 用户 / 角色：账号与权限体系
            containerRegistry.Register<IRepositoryBase<User>, UserRepository>();
            containerRegistry.Register<IRepositoryBase<Role>, RoleRepository>();
            // 信号仓储保持瞬态，避免长期存活的 DbContext 跟踪旧数据
            containerRegistry.Register<ISignalRepository, SignalRepository>();
            // 信号编辑弹窗：使用 Prism DialogService 弹出（无边框样式见 Themes/WindowStyle.xaml）
            containerRegistry.RegisterDialog<SignalEditDialog, SignalEditDialogViewModel>();
            // 设备类型添加 / 编辑弹窗
            containerRegistry.RegisterDialog<DeviceTypeEditDialog, DeviceTypeEditDialogViewModel>();
            // 信号分组添加 / 编辑弹窗
            containerRegistry.RegisterDialog<SignalGroupEditDialog, SignalGroupEditDialogViewModel>();
            // 设备添加 / 编辑弹窗（新增与编辑共用，由 isNew 参数区分）
            containerRegistry.RegisterDialog<DeviceEditDialog, DeviceEditDialogViewModel>();
            // 用户 / 角色管理弹窗
            containerRegistry.RegisterDialog<UserEditDialog, UserEditDialogViewModel>();
            containerRegistry.RegisterDialog<RoleEditDialog, RoleEditDialogViewModel>();
            containerRegistry.RegisterDialog<PermissionEditDialog, PermissionEditDialogViewModel>();

            // 反射自动注册所有 View（按需加载的关键）
            var assembly = Assembly.GetExecutingAssembly();
            var viewNamespace = "Platform.Client.Views.UserControls";

            // 扫描 Views.UserControls 下的所有 UserControl
            var viewTypes = assembly.GetTypes()
                .Where(
                    t => t.IsClass &&
                        !t.IsAbstract &&
                        typeof(UserControl).IsAssignableFrom(t) &&
                        (t.Namespace == viewNamespace) &&
                        !t.Name.Contains("Dialog"));

            foreach (var viewType in viewTypes)
            {
                containerRegistry.RegisterForNavigation(viewType, viewType.Name);
            }
            // 登录窗口：查看名 LoginWindow 不符合默认约定（LoginWindowViewModel），显式映射到 LoginViewModel
            ViewModelLocationProvider.Register<LoginWindow, LoginViewModel>();
            containerRegistry.Register<LoginWindow>();
            containerRegistry.Register<LoginViewModel>();
            containerRegistry.RegisterSingleton<IMenuService, MenuService>();
        }

        protected override void OnInitialized()
        {
            // 登录前播种默认角色与管理员账号，保证至少存在一个可登录账号
            try
            {
                // 这里运行在 UI（Dispatcher）线程上：如果直接 GetAwaiter().GetResult()，
                // EnsureAsync 内部 await 的续体会被投递回已经被阻塞的 Dispatcher，双方互等，
                // 造成死锁——登录窗口永远显示不出来。放到线程池执行即可避开该同步上下文。
                Task.Run(() => IdentitySeed.EnsureAsync(
                        Container.Resolve<IRepositoryBase<Role>>(),
                        Container.Resolve<IRepositoryBase<User>>()))
                    .GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                LoggerFactory.LogError("初始化用户与角色数据失败：{0}", ex.Message);
            }

            // 先登录：登录窗口关闭且会话有效后，才通过 base.OnInitialized 显示主窗口
            if (!ShowLogin())
            {
                Shutdown();
                return;
            }

            base.OnInitialized();
            // 初始页面（首页）由 MainWindowViewModel 在构造时以标签页形式打开
        }

        /// <summary>
        /// 弹出登录窗口。启动时和退出登录后共用；返回登录窗口关闭时是否已建立会话。 每次从容器取新实例，输入框和校验提示都从空状态开始。
        /// </summary>
        public bool ShowLogin(Window? owner = null)
        {
            var loginWindow = Container.Resolve<LoginWindow>();
            if (owner != null && !ReferenceEquals(owner, loginWindow))
                loginWindow.Owner = owner;

            loginWindow.ShowDialog();
            return AppSession.IsAuthenticated;
        }

        protected override void ConfigureModuleCatalog(IModuleCatalog moduleCatalog)
        {
            base.ConfigureModuleCatalog(moduleCatalog);
            moduleCatalog.AddModule<Platform.DeviceModule.DeviceMModule>();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // 保存配置
            LoggerFactory.LogInfo("Application exited");
            base.OnExit(e);
        }
    }
}