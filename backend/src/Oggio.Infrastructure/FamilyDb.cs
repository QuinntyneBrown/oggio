using Microsoft.EntityFrameworkCore;
namespace Oggio.Infrastructure;

public sealed class FamilyDb(DbContextOptions<FamilyDb> options) : DbContext(options)
{
    public DbSet<FamilyRow> Families => Set<FamilyRow>();
    public DbSet<FeedRow> Feeds => Set<FeedRow>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<FeedRow>().Property(x => x.Id).HasMaxLength(450);
        var row = model.Entity<FamilyRow>();
        row.Property(x => x.Id).HasMaxLength(64);
        row.Property(x => x.Version).IsConcurrencyToken();
    }
}
