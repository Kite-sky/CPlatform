namespace Platform.Client.Models.Entity
{
    /// <summary>通用下拉筛选项：显示文本 + 对应值</summary>
    public class FilterOption
    {
        public string Label { get; set; } = string.Empty;
        public bool? Value { get; set; }
    }
}
