using Platform.Model.Model;

namespace Platform.Model.Repository
{
    /// <summary>
    /// 用户仓储实现
    /// </summary>
    public class UserRepository : RepositoryBase<User>
    {
        public UserRepository(PlatformDbContext dbContext)
            : base(dbContext)
        {
        }
    }
}
