using Microsoft.EntityFrameworkCore;
using Platform.Model.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Model.Repository
{
    public class PlatformDbContext : DbContext
    {
        // EF 每次 new DbContext 都会走构造函数，DDL 只对同一个连接串执行一次
        private static readonly HashSet<string> InitializedDatabases = new(StringComparer.OrdinalIgnoreCase);
        private static readonly object SchemaLock = new();

        public PlatformDbContext(DbContextOptions<PlatformDbContext> options)
            : base(options)
        {
            // 自动创建数据库 + 表
            Database.EnsureCreated();
            // EnsureCreated 不会给已存在的库补新表/改列，dev 阶段先在这里补
            EnsureSchema();
        }

        public DbSet<Device> Devices { get; set; } = default!;

        public DbSet<DeviceSignal> DeviceSignals { get; set; } = default!;

        public DbSet<DeviceType> DeviceTypes { get; set; } = default!;

        public DbSet<SignalGroup> SignalGroups { get; set; } = default!;

        public DbSet<Role> Roles { get; set; } = default!;

        public DbSet<User> Users { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Device>().Property(p => p.DeviceType).HasConversion<string>();
            modelBuilder.Entity<Device>().Property(p => p.ProtocolType).HasConversion<string>();

            modelBuilder.Entity<DeviceSignal>()
                .HasOne(s => s.Device)
                .WithMany(d => d.Signals)
                .HasForeignKey(s => s.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<DeviceSignal>()
                .HasIndex(s => new { s.DeviceId, s.Code })
                .IsUnique();

            modelBuilder.Entity<DeviceType>()
                .HasIndex(t => t.Code)
                .IsUnique();

            modelBuilder.Entity<SignalGroup>()
                .HasIndex(g => g.Code)
                .IsUnique();

            modelBuilder.Entity<Role>()
                .HasIndex(r => r.Name)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.UserName)
                .IsUnique();

            // 删除角色前需先处理其下用户，避免级联删用户
            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        /// <summary>
        /// 仅 MySQL：补建 device_signal 表、修正旧列长度。DDL 需与实体映射保持一致；
        /// 正式环境应改为 EF 迁移。
        /// </summary>
        private void EnsureSchema()
        {
            if (Database.ProviderName?.Contains("MySql", StringComparison.OrdinalIgnoreCase) != true)
                return;

            var connectionString = Database.GetConnectionString() ?? string.Empty;
            lock (SchemaLock)
            {
                if (InitializedDatabases.Contains(connectionString))
                    return;

                // 旧库的 device_type 是 varchar(20)，AcquisitionCardDevice 需要 21 个字符
                Database.ExecuteSqlRaw(
                    "ALTER TABLE `device` MODIFY COLUMN `device_type` varchar(32) NOT NULL;");

                Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS `device_signal` (
                    `id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `device_id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `code` varchar(32) NOT NULL,
                    `name` varchar(50) NOT NULL,
                    `group_name` varchar(20) NOT NULL,
                    `data_type` varchar(20) NOT NULL,
                    `address` varchar(100) NOT NULL,
                    `unit` varchar(20) NOT NULL,
                    `range_text` varchar(50) NOT NULL,
                    `alarm_range` varchar(50) NOT NULL,
                    `sampling` varchar(20) NOT NULL,
                    `access` varchar(10) NOT NULL,
                    `note` varchar(255) NOT NULL,
                    `is_enabled` tinyint(1) NOT NULL DEFAULT 1,
                    `is_deleted` tinyint(1) NOT NULL DEFAULT 0,
                    `create_time` datetime(6) NOT NULL,
                    `update_time` datetime(6) NULL,
                    `create_user` varchar(20) NOT NULL,
                    `update_user` varchar(20) NULL,
                    PRIMARY KEY (`id`),
                    UNIQUE KEY `ix_device_signal_device_id_code` (`device_id`, `code`),
                    CONSTRAINT `fk_device_signal_device_device_id`
                        FOREIGN KEY (`device_id`) REFERENCES `device` (`id`) ON DELETE CASCADE
                ) CHARACTER SET=utf8mb4;
                """);

                Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS `device_type` (
                    `id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `name` varchar(50) NOT NULL,
                    `code` varchar(32) NOT NULL,
                    `description` varchar(255) NOT NULL,
                    `is_deleted` tinyint(1) NOT NULL DEFAULT 0,
                    `create_time` datetime(6) NOT NULL,
                    `update_time` datetime(6) NULL,
                    `create_user` varchar(20) NOT NULL,
                    `update_user` varchar(20) NULL,
                    PRIMARY KEY (`id`),
                    UNIQUE KEY `ix_device_type_code` (`code`)
                ) CHARACTER SET=utf8mb4;
                """);

                Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS `signal_group` (
                    `id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `name` varchar(50) NOT NULL,
                    `code` varchar(32) NOT NULL,
                    `description` varchar(255) NOT NULL,
                    `is_deleted` tinyint(1) NOT NULL DEFAULT 0,
                    `create_time` datetime(6) NOT NULL,
                    `update_time` datetime(6) NULL,
                    `create_user` varchar(20) NOT NULL,
                    `update_user` varchar(20) NULL,
                    PRIMARY KEY (`id`),
                    UNIQUE KEY `ix_signal_group_code` (`code`)
                ) CHARACTER SET=utf8mb4;
                """);

                Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS `role` (
                    `id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `name` varchar(50) NOT NULL,
                    `description` varchar(255) NULL,
                    `icon` varchar(50) NOT NULL,
                    `is_enabled` tinyint(1) NOT NULL DEFAULT 1,
                    `is_system` tinyint(1) NOT NULL DEFAULT 0,
                    `permissions` varchar(500) NOT NULL,
                    `is_deleted` tinyint(1) NOT NULL DEFAULT 0,
                    `create_time` datetime(6) NOT NULL,
                    `update_time` datetime(6) NULL,
                    `create_user` varchar(20) NOT NULL,
                    `update_user` varchar(20) NULL,
                    PRIMARY KEY (`id`),
                    UNIQUE KEY `ix_role_name` (`name`)
                ) CHARACTER SET=utf8mb4;
                """);

                Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS `user` (
                    `id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `user_name` varchar(50) NOT NULL,
                    `display_name` varchar(50) NULL,
                    `password_hash` varchar(200) NOT NULL,
                    `email` varchar(100) NULL,
                    `phone` varchar(20) NULL,
                    `remark` varchar(255) NULL,
                    `role_id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `is_enabled` tinyint(1) NOT NULL DEFAULT 1,
                    `last_login_time` datetime(6) NULL,
                    `is_deleted` tinyint(1) NOT NULL DEFAULT 0,
                    `create_time` datetime(6) NOT NULL,
                    `update_time` datetime(6) NULL,
                    `create_user` varchar(20) NOT NULL,
                    `update_user` varchar(20) NULL,
                    PRIMARY KEY (`id`),
                    UNIQUE KEY `ix_user_user_name` (`user_name`),
                    KEY `ix_user_role_id` (`role_id`),
                    CONSTRAINT `fk_user_role_role_id` FOREIGN KEY (`role_id`) REFERENCES `role` (`id`) ON DELETE RESTRICT
                ) CHARACTER SET=utf8mb4;
                """);

                InitializedDatabases.Add(connectionString);
            }
        }
    }
}