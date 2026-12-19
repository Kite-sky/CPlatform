using Platform.Model.Model;

namespace Platform.Model.Repository
{
    /// <summary>
    /// 角色仓储实现
    /// </summary>
    public class RoleRepository : RepositoryBase<Role>
    {
        public RoleRepository(PlatformDbContext dbContext)
            : base(dbContext)
        {
        }
    }
}
