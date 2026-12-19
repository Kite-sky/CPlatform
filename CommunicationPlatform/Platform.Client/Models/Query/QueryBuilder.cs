using System.DirectoryServices.ActiveDirectory;
using System.Linq.Expressions;

namespace Platform.Client.Models.Query
{
    /// <summary>
    /// 创建一个查询构建器类
    /// </summary>
    /// <typeparam name="T"></typeparam>
    internal class QueryBuilder<T>
    {
        private readonly List<QueryCondition> _conditions = new();

        public QueryBuilder<T> Add(
            string propertyName,
            object? value,
            QueryOperator operatorType = QueryOperator.Equal,
            string? targetProperty = null)
        {
            if (ShouldIncludeValue(value))
            {
                _conditions.Add(new QueryCondition
                {
                    PropertyName = propertyName,
                    Value = value,
                    Operator = operatorType,
                    TargetProperty = targetProperty
                });
            }
            return this;
        }

        // 便捷方法
        public QueryBuilder<T> AddEqual(string propertyName, object? value, string? targetProperty = null)
            => Add(propertyName, value, QueryOperator.Equal, targetProperty);

        public QueryBuilder<T> AddNotEqual(string propertyName, object? value, string? targetProperty = null)
            => Add(propertyName, value, QueryOperator.NotEqual, targetProperty);

        public QueryBuilder<T> AddContains(string propertyName, object? value, string? targetProperty = null)
            => Add(propertyName, value, QueryOperator.Contains, targetProperty);

        public QueryBuilder<T> AddGreaterThan(string propertyName, object? value, string? targetProperty = null)
            => Add(propertyName, value, QueryOperator.GreaterThan, targetProperty);

        public QueryBuilder<T> AddGreaterThanOrEqual(string propertyName, object? value, string? targetProperty = null)
            => Add(propertyName, value, QueryOperator.GreaterThanOrEqual, targetProperty);

        public QueryBuilder<T> AddLessThan(string propertyName, object? value, string? targetProperty = null)
            => Add(propertyName, value, QueryOperator.LessThan, targetProperty);

        public QueryBuilder<T> AddLessThanOrEqual(string propertyName, object? value, string? targetProperty = null)
            => Add(propertyName, value, QueryOperator.LessThanOrEqual, targetProperty);

        public QueryBuilder<T> AddStartWith(string propertyName, object? value, string? targetProperty = null)
            => Add(propertyName, value, QueryOperator.StartsWith, targetProperty);

        public QueryBuilder<T> AddEndWith(string propertyName, object? value, string? targetProperty = null)
            => Add(propertyName, value, QueryOperator.EndsWith, targetProperty);

        private bool ShouldIncludeValue(object? value)
        {
            if (value == null) return false;
            if (value is string str && string.IsNullOrEmpty(str)) return false;
            if (value is Enum && value.Equals(Activator.CreateInstance(value.GetType()))) return false;
            if (value is DateTime dt && dt == default) return false;
            return true;
        }

        public Expression<Func<T, bool>> Build()
        {
            var parameter = Expression.Parameter(typeof(T), "x");
            Expression? body = null;
            foreach (var condition in _conditions)
            {
                var conditionExpr = BuildCondition(parameter, condition);
                body = body == null ? conditionExpr : Expression.AndAlso(body, conditionExpr);
            }
            // 如果没有条件，返回一个始终为真的表达式
            body ??= Expression.Constant(true);
            return Expression.Lambda<Func<T, bool>>(body, parameter);
        }

        private static Expression BuildCondition(ParameterExpression parameter, QueryCondition condition)
        {
            // 目标属性（默认使用 PropertyName）
            var targetPropertyName = condition.TargetProperty ?? condition.PropertyName;
            var property = Expression.Property(parameter, targetPropertyName);
            var propertyType = property.Type;
            //var constant = Expression.Constant(condition.Value);
            // 特殊处理 null 值
            if (condition.Value == null)
            {
                return condition.Operator switch
                {
                    QueryOperator.Equal => Expression.Equal(property, Expression.Constant(null, propertyType)),
                    QueryOperator.NotEqual => Expression.NotEqual(property, Expression.Constant(null, propertyType)),
                    _ => throw new NotSupportedException($"Operator {condition.Operator} not supported for null values")
                };
            }
            var value = condition.Value;
            var valueType = value.GetType();

            // 关键修复：统一转换为可空类型
            Expression constant;
            if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                // 属性是可空类型，将常量也转换为可空类型
                constant = Expression.Constant(value, propertyType);
            }
            else if (!propertyType.IsValueType || Nullable.GetUnderlyingType(propertyType) != null)
            {
                // 其他情况
                constant = Expression.Constant(value, propertyType);
            }
            else
            {
                constant = Expression.Constant(value, propertyType);
            }
            return condition.Operator switch
            {
                QueryOperator.Equal => Expression.Equal(property, constant),
                QueryOperator.NotEqual => Expression.NotEqual(property, constant),
                QueryOperator.GreaterThan => Expression.GreaterThan(property, constant),
                QueryOperator.GreaterThanOrEqual => Expression.GreaterThanOrEqual(property, constant),
                QueryOperator.LessThan => Expression.LessThan(property, constant),
                QueryOperator.LessThanOrEqual => Expression.LessThanOrEqual(property, constant),
                QueryOperator.Contains => Expression.Call(property,
                    typeof(string).GetMethod("Contains", new[] { typeof(string) })!,
                    constant),
                QueryOperator.StartsWith => Expression.Call(property,
                    typeof(string).GetMethod("StartsWith", new[] { typeof(string) })!,
                    constant),
                QueryOperator.EndsWith => Expression.Call(property,
                    typeof(string).GetMethod("EndsWith", new[] { typeof(string) })!,
                    constant),
                _ => Expression.Equal(property, constant)
            };
        }
    }
}