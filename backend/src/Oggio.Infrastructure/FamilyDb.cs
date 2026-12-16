using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure.Scores;
namespace Oggio.Infrastructure;

public sealed class FamilyDb(DbContextOptions<FamilyDb> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<FamilyRow> Families => Set<FamilyRow>();
    public DbSet<FeedRow> Feeds => Set<FeedRow>();
    public DbSet<ScoreRow> EventScores => Set<ScoreRow>();
    public DbSet<AdminDocument> AdminDocuments => Set<AdminDocument>();
    public DbSet<AdminPhoto> AdminPhotos => Set<AdminPhoto>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<FeedRow>().Property(x => x.Id).HasMaxLength(450);
        model.Entity<ScoreRow>().Property(x => x.Id).HasMaxLength(64);
        model.Entity<ScoreRow>().Property(x => x.Version).IsConcurrencyToken();
        var row = model.Entity<FamilyRow>();
        row.Property(x => x.Id).HasMaxLength(64);
        row.Property(x => x.Version).IsConcurrencyToken();
        var document = model.Entity<AdminDocument>();
        document.Property(x => x.Id).HasMaxLength(64);
        document.Property(x => x.Version).IsConcurrencyToken();
        document.HasData(new AdminDocument { Id = "directory", Data = "[]" },
            new AdminDocument { Id = "catalogue", Data = "{}" },
            new AdminDocument { Id = "carousels", Data = "{}" });
    }
}
