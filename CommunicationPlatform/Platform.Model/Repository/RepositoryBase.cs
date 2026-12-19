using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Platform.Model.Repository
{
    /// <summary>
    /// 泛型仓储基类 自动适配 EF Core 支持的所有数据库
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    public abstract class RepositoryBase<T> : IRepositoryBase<T> where T : class
    {
        protected readonly DbContext _dbContext = default!;
        protected readonly DbSet<T> _dbSet = default!;

        public RepositoryBase(DbContext dbContext)
        {
            this._dbContext = dbContext ?? throw new ArgumentNullException(nameof(DbContext));
            this._dbSet = _dbContext.Set<T>();
        }

        public int Add(T entity)
        {
            _dbSet.Add(entity);
            return SaveChanges();
        }

        public async Task<int> AddAsync(T entity)
        {
            await _dbSet.AddAsync(entity);
            return await SaveChangesAsync();
        }

        public int AddRange(IEnumerable<T> entities)
        {
            _dbSet.AddRange(entities);
            return SaveChanges();
        }

        public async Task<int> AddRangeAsync(IEnumerable<T> entities)
        {
            await _dbSet.AddRangeAsync(entities);
            return await SaveChangesAsync();
        }

        public async Task<bool> AnyAsync(Expression<Func<T, bool>> expression)
        {
            return await _dbSet.AnyAsync(expression);
        }

        public async Task<long> CountAsync(Expression<Func<T, bool>> expression)
        {
            return await _dbSet.LongCountAsync(expression);
        }

        public int Delete(T entity)
        {
            _dbSet.Remove(entity);
            return SaveChanges();
        }

        public int DeleteRange(IEnumerable<T> entities)
        {
            _dbSet.RemoveRange(entities);
            return SaveChanges();
        }

        public T FirstOrDefault(Expression<Func<T, bool>> filter)
        {
            return _dbSet.FirstOrDefault(filter);
        }

        public Task<T> FirstOrDefaultAsync(Expression<Func<T, bool>> filter)
        {
            return _dbSet.FirstOrDefaultAsync(filter);
        }

        public IEnumerable<T> GetAll()
        {
            return _dbSet.ToList();
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            return await _dbSet.ToListAsync();
        }

        public IEnumerable<T> GetList(Expression<Func<T, bool>> filter)
        {
            return _dbSet.Where(filter).ToList();
        }

        public async Task<IEnumerable<T>> GetListAsync(Expression<Func<T, bool>> filter)
        {
            return await _dbSet.Where(filter).ToListAsync();
        }

        public async Task<(IReadOnlyList<T> Items, int TotalCount)> GetPageAsync(
            Expression<Func<T, bool>>? filter,
            int pageIndex,
            int pageSize,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null)
        {
            pageIndex = Math.Max(1, pageIndex);
            pageSize = pageSize <= 0 ? 10 : pageSize;

            IQueryable<T> query = _dbSet;
            if (filter != null)
                query = query.Where(filter);

            // 总条数在排序前统计，避免子查询里带 ORDER BY
            var totalCount = await query.CountAsync();

            // 未指定排序时数据库返回顺序不稳定，跨页容易出现重复/漏行，调用方应始终传入稳定排序
            if (orderBy != null)
                query = orderBy(query);

            var items = await query
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public int SaveChanges()
        {
            return _dbContext.SaveChanges();
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _dbContext.SaveChangesAsync();
        }

        public int Update(T entity)
        {
            _dbSet.Update(entity);
            return SaveChanges();
        }

        public int UpdateRange(IEnumerable<T> entities)
        {
            _dbSet.UpdateRange(entities);
            return SaveChanges();
        }
    }
}