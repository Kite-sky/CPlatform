using Platform.Client.Models.Entity;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace Platform.Client.Services.IServices
{
    /// <summary>
    /// 菜单服务接口
    /// </summary>
    public interface IMenuService
    {
        /// <summary>
        /// 主菜单集合
        /// </summary>
        /// <returns></returns>
        ObservableCollection<MenuItemModel> MainMenuItems { get; }

        /// <summary>
        /// 注册模块菜单
        /// </summary>
        /// <param name="moduleName"></param>
        /// <param name="menuItem"></param>
        void RegisterModuleMenu(string moduleName, MenuItemModel menuItem);

        /// <summary>
        /// 初始化默认系统菜单
        /// </summary>
        void InitializeSystemMenus();

        /// <summary>
        /// 清空所有菜单
        /// </summary>
        void ClearAll();

        /// <summary>
        /// 添加顶级菜单
        /// </summary>
        void AddMenuItem(MenuItemModel menuItem);

        /// <summary>
        /// 移除菜单
        /// </summary>
        void RemoveMenuItem(string header);
    }
}