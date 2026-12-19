using Platform.Model.Model;

namespace Platform.Model.Repository
{
    /// <summary>
    /// 设备类型仓储：增删改查由泛型基类提供
    /// </summary>
    public class DeviceTypeRepository : RepositoryBase<DeviceType>
    {
        public DeviceTypeRepository(PlatformDbContext dbContext)
            : base(dbContext)
        {
        }
    }
}
