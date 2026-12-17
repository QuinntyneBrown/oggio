using System.Globalization;
using Oggio.Api.Accounts;

namespace Oggio.Api.Email;

/// <summary>Links in a collection's emails. They name a subscription and hold no address (L2-335 criterion 9).</summary>
public sealed class CollectionTokens(UnsubscribeTokens tokens, TimeProvider clock)
{
    /// <summary>How long a confirmation link works, and how long an address that is never confirmed is kept.</summary>
    public static readonly TimeSpan Life = TimeSpan.FromDays(7);
    // Keeps this link from ever reading as one that stops emails.
    private const string Prefix = "collection-confirm";
    private const string StopPrefix = "collection";
    private static readonly TimeSpan StopLife = TimeSpan.FromDays(90);

    public string Confirm(Guid subscription, DateTimeOffset sentAt) =>
        tokens.Sign(FormattableString.Invariant($"{Prefix}.{subscription:N}.{sentAt.Add(Life).ToUnixTimeSeconds()}"));

    /// <summary>A link that stops one subscription (L2-338 criterion 2).</summary>
    public string Unsubscribe(Guid subscription) =>
        tokens.Sign(FormattableString.Invariant($"{StopPrefix}.{subscription:N}.{clock.GetUtcNow().Add(StopLife).ToUnixTimeSeconds()}"));

    /// <summary>The subscription a stop link names, or null when it has ended or was not signed here.</summary>
    public Guid? ReadStop(string? link) => Read(StopPrefix, link);

    /// <summary>The subscription a confirmation link names, or null when it has ended or was not signed here.</summary>
    public Guid? ReadConfirm(string? link) => Read(Prefix, link);

    private Guid? Read(string prefix, string? link) =>
        tokens.Open(link)?.Split('.') is [var named, var id, var until] && named == prefix && Guid.TryParseExact(id, "N", out var subscription) &&
        long.TryParse(until, CultureInfo.InvariantCulture, out var expiry) && expiry > clock.GetUtcNow().ToUnixTimeSeconds()
            ? subscription : null;
}
