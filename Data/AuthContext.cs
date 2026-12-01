using AuthenticationAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace AuthenticationAPI.Data;

public class AuthContext(DbContextOptions<AuthContext> options)
: DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<WorkPage> WorkPages => Set<WorkPage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkPage>()
            .HasMany(m => m.Users)
            .WithOne(a => a.WorkPage)
            .HasForeignKey(m => m.WorkPageId)
            .IsRequired(false);

        modelBuilder.Entity<User>()
            .HasOne(m => m.WorkPage)
            .WithMany(u => u.Users)
            .HasForeignKey(mu => mu.WorkPageId)
            .IsRequired(false);
    }
}

