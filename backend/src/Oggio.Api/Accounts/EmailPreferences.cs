using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

/// <summary>L2-187: the emails a signed-in family chose. The page offers them only once email is delivered.</summary>
public sealed class EmailPreferences(FamilyDb db, TimeProvider clock, IConfiguration config, IEnumerable<Email.IMailSender> mail,
    UnsubscribeTokens unsubscribe)
{
    public static readonly string[] Times = ["06:30", "07:00", "07:30", "08:00", "09:00"];
    public bool Available => config.GetValue<bool>("Email:Delivery") && mail.LastOrDefault() is { Ready: true }
        && unsubscribe.Ready;

    /// <summary>Saves only what the change names, so two rows saving at once keep both answers.</summary>
    public Task Save(Guid account, bool? emailPick, string? emailTime, bool? weeklyLookAhead, CancellationToken token) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async ct =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await Apply(account, emailPick, emailTime, weeklyLookAhead, ct);
            await transaction.CommitAsync(ct);
        }, token);

    private async Task Apply(Guid account, bool? emailPick, string? emailTime, bool? weeklyLookAhead, CancellationToken token)
    {
        var mine = db.Accounts.Where(x => x.Id == account);
        DateTimeOffset? now = clock.GetUtcNow();
        if (emailPick is { } email)
            await mine.Where(x => !email || !x.EmailPick || x.EmailPickConsentAt == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.EmailPick, email)
                    .SetProperty(x => x.EmailPickConsentAt, email ? now : null), token);
        if (emailTime != null)
            await mine.ExecuteUpdateAsync(set => set.SetProperty(x => x.EmailTime, emailTime), token);
        if (weeklyLookAhead is { } weekly)
            await mine.Where(x => !weekly || !x.WeeklyLookAhead || x.WeeklyLookAheadConsentAt == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.WeeklyLookAhead, weekly)
                    .SetProperty(x => x.WeeklyLookAheadConsentAt, weekly ? now : null), token);
        if (emailPick == false || weeklyLookAhead == false)
            await db.EmailSends.Where(x => x.AccountId == account &&
                    (x.State == EmailSendState.Queued || x.State == EmailSendState.Retry) &&
                    ((emailPick == false && x.Kind == UnsubscribeTokens.Morning) ||
                     (weeklyLookAhead == false && x.Kind == UnsubscribeTokens.Sunday)))
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, EmailSendState.Skipped), token);
    }

    /// <summary>L2-192: turns one kind of email off, and nothing else.</summary>
    public Task Stop(Guid account, string kind, CancellationToken token) =>
        Save(account, kind == UnsubscribeTokens.Morning ? false : null, null,
            kind == UnsubscribeTokens.Sunday ? false : null, token);
}

/// <summary>
/// L2-192: the signed value in an unsubscribe link. It names an account, a kind of email and an
/// expiry, holds no address and works without a session.
/// </summary>
public sealed class UnsubscribeTokens(TimeProvider clock, IConfiguration config)
{
    public const string Morning = "morning", Sunday = "sunday";
    private static readonly TimeSpan Life = TimeSpan.FromDays(90);

    // Both the account page and the send job need a usable key before offering email.
    public bool Ready => Key != null;

    private byte[]? Key
    {
        get
        {
            if (config["Email:UnsubscribeKey"] is not { Length: > 0 } value) return null;
            var key = new byte[32];
            return Convert.TryFromBase64String(value, key, out var size) && size == key.Length ? key : null;
        }
    }

    public string Issue(Guid account, string kind)
    {
        var expiry = clock.GetUtcNow().Add(Life).ToUnixTimeSeconds();
        return Sign($"{account:N}.{kind}.{expiry}");
    }

    private byte[] Required => Key ?? throw new InvalidOperationException("No unsubscribe key.");

    /// <summary>A keyed hash, for a value that must be recognised again and never read back.</summary>
    internal string Digest(string value) => Convert.ToHexString(HMACSHA256.HashData(Required, Encoding.UTF8.GetBytes(value)));

    internal string Sign(string value)
    {
        var payload = Encoding.UTF8.GetBytes(value);
        return Base64Url.EncodeToString(payload) + "." + Base64Url.EncodeToString(HMACSHA256.HashData(Required, payload));
    }

    /// <summary>What was signed, or null when this key did not sign it.</summary>
    internal string? Open(string? token)
    {
        if (Key is not { } key || token is not { Length: > 0 and <= 256 }) return null;
        var halves = token.Split('.');
        if (halves.Length != 2 || Decode(halves[0]) is not { } payload || Decode(halves[1]) is not { } signature ||
            // Compare the text too: the last character of base64 has spare bits.
            Base64Url.EncodeToString(signature) != halves[1] ||
            !CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(key, payload), signature))
            return null;
        return Encoding.UTF8.GetString(payload);
    }

    public (Guid Account, string Kind)? Read(string? token)
    {
        if (Open(token)?.Split('.') is not { } parts) return null;
        return parts.Length == 3 && Guid.TryParseExact(parts[0], "N", out var account) &&
            parts[1] is Morning or Sunday && long.TryParse(parts[2], out var expiry) &&
            expiry > clock.GetUtcNow().ToUnixTimeSeconds()
                ? (account, parts[1])
                : null;
    }

    private static byte[]? Decode(string text) => Base64Url.IsValid(text) ? Base64Url.DecodeFromChars(text) : null;
}
