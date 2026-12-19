using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace Platform.Client.Models.Query
{
    internal static class QueryExtensions
    {
        /// <summary>
        /// Fluent 风格的链式调用
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="query"></param>
        /// <returns></returns>
        public static QueryBuilder<T> CreateBuilder<T>(this IQuery<T> query)
        {
            return new QueryBuilder<T>();
        }
    }
}