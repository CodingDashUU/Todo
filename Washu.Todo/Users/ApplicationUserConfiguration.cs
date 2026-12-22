namespace Washu.Todo.Users;

using Constants;
using Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> entity)
    {
        entity.Property(u => u.Username).HasColumnType("citext");
        entity.Property(u => u.Email).HasColumnType("citext");
        entity.Property(u => u.GoogleSubject).HasMaxLength(255);
        entity.HasUniqueIndexes(
            u => u.Username,
            u => u.Email,
            u => u.GoogleSubject
        );
        entity.ToTable(t =>
        {
            t.HasMaxLengthCheckConstraint(p => p.Username, 128);
            t.HasMaxLengthCheckConstraint(p => p.DisplayName, 50);
            t.HasAllowedCharactersCheckConstraint(p => p.DisplayName, $"{CharacterSet.Letters} ");
            t.HasAllowedCharactersCheckConstraint(p => p.Username, $"{CharacterSet.Alphanumeric}_-");
            t.HasAllowedFirstCharacterCheckConstraint(p => p.Username, CharacterSet.Letters);
            t.HasMaxLengthCheckConstraint(p => p.Email, 255);
            t.HasEmailCheckConstraint(p => p.Email);
        });
        entity.Property(u => u.RowVersion).IsRowVersion();
    }
}