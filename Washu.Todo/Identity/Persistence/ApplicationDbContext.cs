namespace Washu.Todo.Identity.Persistence;

using Microsoft.EntityFrameworkCore;
using Roles;
using System.Reflection;
using Tasks;
using TodoList;
using Users;

public class ApplicationDbContext(DbContextOptions options)
    : DbContext(options)
{
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<ApplicationRole> Roles => Set<ApplicationRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<TodoList> TodoLists => Set<TodoList>();
    public DbSet<TaskEntry> Tasks => Set<TaskEntry>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("citext");
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}