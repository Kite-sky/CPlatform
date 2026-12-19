using Microsoft.EntityFrameworkCore;
using Platform.Model.Model;

namespace Platform.Model.Repository
{
    /// <summary>
    /// 设备仓储实现
    /// </summary>
    public class DeviceRepository : RepositoryBase<Device>, IDeviceRepository
    {
        public DeviceRepository(PlatformDbContext dbContext)
            : base(dbContext)
        {
        }
    }
}