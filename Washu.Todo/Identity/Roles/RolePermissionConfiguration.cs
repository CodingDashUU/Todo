namespace Washu.Todo.Identity.Roles;

using Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> entity)
    {
        entity.HasOne(rp => rp.Role)
            .WithMany(r => r.Permissions)
            .HasForeignKey(u => u.RoleId);
        entity.HasKey(u => new { u.RoleId, u.Name });
        entity.Property(rp => rp.Name).HasColumnType("citext");
        entity.ToTable<RolePermission>(t =>
        {
            t.HasMaxLengthCheckConstraint(p => p.Name, 64);
        });
    }
}