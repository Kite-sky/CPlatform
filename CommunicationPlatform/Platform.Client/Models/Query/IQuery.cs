using System.Linq.Expressions;

namespace Platform.Client.Models.Query
{
    internal interface IQuery<T>
    {
        Expression<Func<T, bool>> ToExpression();
    }
}