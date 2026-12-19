using Platform.Client.Models.Entity;
using Platform.Model.Model;
using Platform.Model.Repository;

namespace Platform.Client.Services
{
    /// <summary>
    /// 首次启动播种：角色表为空时插入系统预置角色（管理员 / 操作员），
    /// 用户表为空时插入默认管理员账号（admin / admin123）。
    /// 登录前调用，保证至少存在一个可登录账号。
    /// </summary>
    public static class IdentitySeed
    {
        public static async Task EnsureAsync(IRepositoryBase<Role> roleRepository, IRepositoryBase<User> userRepository)
        {
            var hasRoles = await roleRepository.AnyAsync(_ => true);
            Guid adminRoleId;

            if (!hasRoles)
            {
                var adminRole = new Role
                {
                    Name = "管理员",
                    Description = "系统管理员，拥有全部权限",
                    Icon = "ShieldAccount",
                    IsSystem = true,
                    IsEnabled = true,
                    Permissions = PermissionCatalog.Serialize(PermissionCatalog.Administrator),
                    CreateUser = "system",
                };
                var operatorRole = new Role
                {
                    Name = "操作员",
                    Description = "只读监控与数据查看",
                    Icon = "AccountEye",
                    IsSystem = true,
                    IsEnabled = true,
                    Permissions = PermissionCatalog.Serialize(PermissionCatalog.Operator),
                    CreateUser = "system",
                };
                await roleRepository.AddRangeAsync(new[] { adminRole, operatorRole });
                adminRoleId = adminRole.Id;
            }
            else
            {
                var admin = await roleRepository.FirstOrDefaultAsync(r => r.Name == "管理员");
                adminRoleId = admin?.Id ?? Guid.Empty;
            }

            var hasUsers = await userRepository.AnyAsync(_ => true);
            if (!hasUsers && adminRoleId != Guid.Empty)
            {
                var adminUser = new User
                {
                    UserName = "admin",
                    DisplayName = "系统管理员",
                    PasswordHash = PasswordHasher.Hash("admin123"),
                    RoleId = adminRoleId,
                    IsEnabled = true,
                    CreateUser = "system",
                };
                await userRepository.AddAsync(adminUser);
            }
        }
    }
}
