using System;
using System.Collections.Generic;

namespace Platform.Client.Services
{
    /// <summary>
    /// 当前登录会话。登录成功后由 LoginViewModel 写入，主窗口等位置读取。
    /// 仅保存在进程内，应用退出即失效。
    /// </summary>
    public static class AppSession
    {
        public static bool IsAuthenticated { get; private set; }
        public static string UserName { get; private set; } = string.Empty;
        public static string RoleName { get; private set; } = string.Empty;
        public static string RoleDescription { get; private set; } = string.Empty;

        /// <summary>当前角色拥有的权限码，菜单过滤和操作校验都以此为准</summary>
        public static IReadOnlyCollection<string> Permissions { get; private set; } = Array.Empty<string>();

        public static void SignIn(string userName, string roleName, string roleDescription, IEnumerable<string> permissions)
        {
            IsAuthenticated = true;
            UserName = userName;
            RoleName = roleName;
            RoleDescription = roleDescription;
            Permissions = new HashSet<string>(permissions);
        }

        public static bool HasPermission(string permission)
            => !string.IsNullOrEmpty(permission) && Permissions.Contains(permission);

        public static void SignOut()
        {
            IsAuthenticated = false;
            UserName = string.Empty;
            RoleName = string.Empty;
            RoleDescription = string.Empty;
            Permissions = Array.Empty<string>();
        }
    }
}
