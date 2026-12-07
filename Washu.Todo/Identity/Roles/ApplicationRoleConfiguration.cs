namespace Washu.Todo.Identity.Roles;

using Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ApplicationRoleConfiguration : IEntityTypeConfiguration<ApplicationRole>
{
    public void Configure(EntityTypeBuilder<ApplicationRole> entity)
    {
        entity.Property(u => u.Name).HasColumnType("citext");
        entity.HasUniqueIndex(u => u.Name);
        entity.ToTable<ApplicationRole>(t =>
        {
            t.HasMaxLengthCheckConstraint(p => p.Name, 128);
        });
    }
}