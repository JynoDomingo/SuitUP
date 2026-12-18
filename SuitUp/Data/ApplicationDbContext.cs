using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SuitUp.Models;

namespace SuitUp.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Suit> Suits => Set<Suit>();
    public DbSet<Rental> Rentals => Set<Rental>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(100);
            e.Property(u => u.Address).HasMaxLength(250);
        });

        builder.Entity<Rental>(e =>
        {
            e.HasOne(r => r.Suit).WithMany(s => s.Rentals).HasForeignKey(r => r.SuitId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(r => new { r.SuitId, r.StartDate, r.EndDate });
            e.HasIndex(r => r.ClientName);
        });

        builder.Entity<Notification>(e =>
        {
            e.HasOne(n => n.RecipientUser).WithMany().HasForeignKey(n => n.RecipientUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(n => n.RelatedTransaction).WithMany().HasForeignKey(n => n.RelatedTransactionId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(n => new { n.RecipientUserId, n.IsRead });
        });
    }
}
