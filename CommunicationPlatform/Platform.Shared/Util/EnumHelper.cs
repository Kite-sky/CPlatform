using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace Platform.Shared.Util
{
    public static class EnumHelper
    {
        /// <summary>取枚举值的 [Description] 文案，没有则退回枚举名</summary>
        public static string GetDescription<T>(T value) where T : Enum
        {
            var field = typeof(T).GetField(value.ToString());
            var desc = field?.GetCustomAttributes(typeof(DescriptionAttribute), false).FirstOrDefault() as DescriptionAttribute;
            return desc?.Description ?? value.ToString();
        }

        public static List<EnumItem> GetEnumItems<T>() where T : Enum
        {
            var enumValues = Enum.GetValues(typeof(T));
            var list = new List<EnumItem>();
            foreach (var e in enumValues)
            {
                var field = e.GetType().GetField(e.ToString());
                var desc = field?.GetCustomAttributes(typeof(DescriptionAttribute), false).FirstOrDefault() as DescriptionAttribute;
                list.Add(new EnumItem
                {
                    Name = desc?.Description ?? e.ToString(),
                    Value = e
                });
            }
            return list;
        }
    }

    // 辅助类
    public class EnumItem
    {
        public required string Name { get; set; }
        public required object Value { get; set; }
    }
}