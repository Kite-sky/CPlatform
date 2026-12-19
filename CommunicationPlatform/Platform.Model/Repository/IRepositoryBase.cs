using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace Platform.Model.Repository
{
    public interface IRepositoryBase<T> where T : class
    {
        #region 查询

        // 获取所有数据
        IEnumerable<T> GetAll();

        Task<IEnumerable<T>> GetAllAsync();

        // 根据条件获取数据
        IEnumerable<T> GetList(Expression<Func<T, bool>> filter);

        Task<IEnumerable<T>> GetListAsync(Expression<Func<T, bool>> filter);

        // 数据库分页查询：返回指定页数据与满足条件的总条数（一次往返里走 Count + Skip/Take）
        Task<(IReadOnlyList<T> Items, int TotalCount)> GetPageAsync(
            Expression<Func<T, bool>>? filter,
            int pageIndex,
            int pageSize,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null);

        // 单个查询
        T FirstOrDefault(Expression<Func<T, bool>> filter);

        Task<T> FirstOrDefaultAsync(Expression<Func<T, bool>> filter);

        #endregion 查询

        #region 新增

        int Add(T entity);

        Task<int> AddAsync(T entity);

        int AddRange(IEnumerable<T> entities);

        Task<int> AddRangeAsync(IEnumerable<T> entities);

        #endregion 新增

        #region 删除

        int Delete(T entity);

        int DeleteRange(IEnumerable<T> entities);

        #endregion 删除

        #region 更新

        int Update(T entity);

        int UpdateRange(IEnumerable<T> entities);

        #endregion 更新

        #region 其他

        Task<bool> AnyAsync(Expression<Func<T, bool>> expression);

        Task<long> CountAsync(Expression<Func<T, bool>> expression);

        #endregion 其他

        /// <summary>
        /// 统一提交保存
        /// </summary>
        Task<int> SaveChangesAsync();

        int SaveChanges();
    }
}