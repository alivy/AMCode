using AMApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AMApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<PagePermission> PagePermissions => Set<PagePermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
            e.Property(u => u.Role).HasMaxLength(20).HasDefaultValue("User");
        });

        modelBuilder.Entity<PagePermission>(e =>
        {
            e.HasIndex(p => new { p.UserId, p.PageKey }).IsUnique();
            e.HasOne(p => p.User)
             .WithMany(u => u.PagePermissions)
             .HasForeignKey(p => p.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
