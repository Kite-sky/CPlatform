using Platform.Core.Enum;
using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Context
{

    /// <summary>
    /// 提供有关应用程序的信息，包括其类型、平台、标题和系统运行时间。
    /// </summary>
    /// <remarks>此接口旨在提供有关应用程序环境的基本信息,实现时应确保所提供的信息准确且最新。</remarks>
    public interface IApplicationInfoProvider
    {
        /// <summary>
        /// 获取应用程序的类型。
        /// </summary>
        ApplicationType ApplicationType { get; }

        /// <summary>
        /// 获取应用程序正在运行的平台。
        /// </summary>
        Platfrom Platfrom { get; }

        /// <summary>
        /// 应用程序标题
        /// </summary>
        string ApplicationTitle { get; }

        /// <summary>
        /// 获取系统总运行时间（以毫秒为单位）。
        /// </summary>
        long UptimeMilliseconds { get; }
    }
}
