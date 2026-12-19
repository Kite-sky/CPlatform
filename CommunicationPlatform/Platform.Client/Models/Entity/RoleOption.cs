using PropertyChanged;
using System;
using System.Collections.Generic;

namespace Platform.Client.Models.Entity
{
    /// <summary>
    /// 登录角色选项：名称 + 权限说明 + 图标（MaterialDesign PackIcon Kind 字符串）+ 权限码
    /// </summary>
    [AddINotifyPropertyChangedInterface]
    public class RoleOption
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;

        /// <summary>该角色拥有的权限码集合</summary>
        public IReadOnlyList<string> Permissions { get; set; } = Array.Empty<string>();
    }
}
