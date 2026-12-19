using Microsoft.EntityFrameworkCore;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Model.Model
{
    public abstract class EntityBase
    {
        [Column("id")]
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Column("is_deleted")]
        public bool IsDeleted { get; set; } = false;

        [Description("创建时间")]
        [Browsable(true)]
        [Column("create_time")]
        public DateTime CreateTime { get; set; } = DateTime.Now;

        [Column("update_time")]
        public DateTime? UpdateTime { get; set; } = DateTime.Now;

        [Column("create_user", TypeName = "varchar(20)")]
        public string CreateUser { get; set; } = string.Empty;

        [Column("update_user", TypeName = "varchar(20)")]
        public string? UpdateUser { get; set; }
    }
}