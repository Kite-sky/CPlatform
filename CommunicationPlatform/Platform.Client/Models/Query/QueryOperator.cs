namespace Platform.Client.Models.Query
{
    internal enum QueryOperator
    {
        Equal,
        NotEqual,
        GreaterThan,
        GreaterThanOrEqual,
        LessThan,
        LessThanOrEqual,
        Contains,
        StartsWith,
        EndsWith
    }

    // 条件定义
    internal class QueryCondition
    {
        public string PropertyName { get; set; } = "";      // 实体属性名
        public object? Value { get; set; }                  // 比较值
        public QueryOperator Operator { get; set; } = QueryOperator.Equal;
        public string? TargetProperty { get; set; }         // 可指定不同的目标属性（如 StartTime -> CreateTime）
    }
}