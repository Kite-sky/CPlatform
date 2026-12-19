using Microsoft.EntityFrameworkCore;
using Platform.Model.Model;

namespace Platform.Model.Repository
{
    /// <summary>
    /// 设备信号仓储实现
    /// </summary>
    public class SignalRepository : RepositoryBase<DeviceSignal>, ISignalRepository
    {
        public SignalRepository(PlatformDbContext dbContext)
            : base(dbContext)
        {
        }

        public async Task<int> DeleteByIdsAsync(IEnumerable<Guid> ids)
        {
            var keys = ids.Distinct().ToList();
            if (keys.Count == 0)
                return 0;

            // 同一 DbContext 可能已跟踪这些行，按主键取回再删除，避免附加游离实例冲突
            var entities = await _dbSet.Where(s => keys.Contains(s.Id)).ToListAsync();
            if (entities.Count == 0)
                return 0;

            _dbSet.RemoveRange(entities);
            return await SaveChangesAsync();
        }
    }
}
