using Platform.Model.Model;

namespace Platform.Model.Repository
{
    /// <summary>
    /// 信号分组仓储：增删改查由泛型基类提供
    /// </summary>
    public class SignalGroupRepository : RepositoryBase<SignalGroup>
    {
        public SignalGroupRepository(PlatformDbContext dbContext)
            : base(dbContext)
        {
        }
    }
}
