using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure.Scores;
namespace Oggio.Infrastructure;

public sealed class FamilyDb(DbContextOptions<FamilyDb> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<FamilyRow> Families => Set<FamilyRow>();
    public DbSet<FeedRow> Feeds => Set<FeedRow>();
    public DbSet<TransferSourceRow> TransferSources => Set<TransferSourceRow>();
    public DbSet<ScoreRow> EventScores => Set<ScoreRow>();
    public DbSet<AdminDocument> AdminDocuments => Set<AdminDocument>();
    public DbSet<AdminPhoto> AdminPhotos => Set<AdminPhoto>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
    public DbSet<AccountRow> Accounts => Set<AccountRow>();
    public DbSet<AccountSessionRow> AccountSessions => Set<AccountSessionRow>();
    public DbSet<DeletionKeyRow> DeletionKeys => Set<DeletionKeyRow>();
    public DbSet<ExportRow> Exports => Set<ExportRow>();
    public DbSet<MailSlotRow> MailSlots => Set<MailSlotRow>();
    public DbSet<EmailSendRow> EmailSends => Set<EmailSendRow>();
    public DbSet<PushSendRow> PushSends => Set<PushSendRow>();
    public DbSet<PushSubscriptionRow> PushSubscriptions => Set<PushSubscriptionRow>();
    public DbSet<AuthAttemptRow> AuthAttempts => Set<AuthAttemptRow>();
    public DbSet<PendingIdentityRow> PendingIdentities => Set<PendingIdentityRow>();
    public DbSet<HouseholdKeyRow> HouseholdKeys => Set<HouseholdKeyRow>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        var account = model.Entity<AccountRow>();
        account.Property(x => x.Subject).HasMaxLength(255);
        account.Property(x => x.Email).HasMaxLength(320);
        account.Property(x => x.Name).HasMaxLength(200);
        account.Property(x => x.PictureUrl).HasMaxLength(512);
        account.Property(x => x.HouseholdId).HasMaxLength(64);
        account.Property(x => x.EmailTime).HasMaxLength(5).HasDefaultValue("07:00");
        account.HasIndex(x => x.Subject).IsUnique();
        account.HasIndex(x => x.HouseholdId);
        var pushed = model.Entity<PushSendRow>();
        pushed.HasKey(x => new { x.AccountId, x.LocalDate });
        pushed.Property(x => x.LocalDate).HasMaxLength(10);
        pushed.Property(x => x.PickKey).HasMaxLength(512);
        pushed.HasOne<AccountRow>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
        var export = model.Entity<ExportRow>();
        export.Property(x => x.Status).HasMaxLength(8);
        export.Property(x => x.TokenHash).HasMaxLength(64);
        export.Property(x => x.FileName).HasMaxLength(40);
        export.HasIndex(x => x.AccountId);
        export.HasIndex(x => x.TokenHash);
        export.HasOne<AccountRow>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
        var deletion = model.Entity<DeletionKeyRow>();
        deletion.HasKey(x => x.KeyHash);
        deletion.Property(x => x.KeyHash).HasMaxLength(64);
        model.Entity<MailSlotRow>().Property(x => x.Id).ValueGeneratedNever();
        var send = model.Entity<EmailSendRow>();
        send.HasKey(x => new { x.AccountId, x.Kind, x.LocalDate });
        send.Property(x => x.Kind).HasMaxLength(16);
        send.Property(x => x.LocalDate).HasMaxLength(10);
        send.Property(x => x.State).HasMaxLength(8);
        send.HasOne<AccountRow>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
        var session = model.Entity<AccountSessionRow>();
        session.Property(x => x.Id).HasMaxLength(64);
        session.Property(x => x.Device).HasMaxLength(64);
        session.Property(x => x.City).HasMaxLength(100);
        session.Property(x => x.EndReason).HasMaxLength(32);
        session.HasIndex(x => x.AccountId);
        var push = model.Entity<PushSubscriptionRow>();
        push.Property(x => x.Id).HasMaxLength(64);
        push.Property(x => x.SessionId).HasMaxLength(64);
        push.Property(x => x.Endpoint).HasMaxLength(512);
        push.Property(x => x.P256Dh).HasMaxLength(87);
        push.Property(x => x.Auth).HasMaxLength(22);
        push.HasOne<AccountSessionRow>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
        var attempt = model.Entity<AuthAttemptRow>();
        attempt.Property(x => x.Id).HasMaxLength(64);
        attempt.Property(x => x.Browser).HasMaxLength(64);
        attempt.Property(x => x.Nonce).HasMaxLength(64);
        attempt.Property(x => x.Verifier).HasMaxLength(128);
        attempt.Property(x => x.ReturnTo).HasMaxLength(256);
        var pending = model.Entity<PendingIdentityRow>();
        pending.Property(x => x.Id).HasMaxLength(64);
        pending.Property(x => x.Subject).HasMaxLength(255);
        pending.Property(x => x.Email).HasMaxLength(320);
        pending.Property(x => x.Name).HasMaxLength(200);
        pending.Property(x => x.PictureUrl).HasMaxLength(512);
        pending.Property(x => x.ReturnTo).HasMaxLength(256);
        var key = model.Entity<HouseholdKeyRow>();
        key.Property(x => x.Id).HasMaxLength(64);
        key.Property(x => x.HouseholdId).HasMaxLength(64);
        key.HasIndex(x => x.HouseholdId);
        model.Entity<FeedRow>().Property(x => x.Id).HasMaxLength(450);
        // A save fails when an import or another writer changed the row after it was read.
        model.Entity<FeedRow>().Property(x => x.Revision).IsConcurrencyToken();
        model.Entity<TransferSourceRow>().Property(x => x.Id).HasMaxLength(450);
        model.Entity<TransferSourceRow>().Property(x => x.Format).HasMaxLength(40);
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
            new AdminDocument { Id = "carousels", Data = "{}" },
            new AdminDocument { Id = Carousels.SuggestionStore.Id, Data = "{}" });
    }
}
