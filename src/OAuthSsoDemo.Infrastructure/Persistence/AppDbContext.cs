using Microsoft.EntityFrameworkCore;
using OAuthSsoDemo.Domain.Entities;

namespace OAuthSsoDemo.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(e =>
        {
            e.HasKey(u => u.Id);
            e.Property(u => u.Provider).IsRequired().HasMaxLength(50);
            e.Property(u => u.ProviderKey).IsRequired().HasMaxLength(200);
            e.Property(u => u.Email).HasMaxLength(256);
            e.Property(u => u.DisplayName).HasMaxLength(200);

            // A user is uniquely identified by provider + their id at that provider.
            e.HasIndex(u => new { u.Provider, u.ProviderKey }).IsUnique();
        });
    }
}
