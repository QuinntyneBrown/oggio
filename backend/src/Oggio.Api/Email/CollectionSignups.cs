using Microsoft.EntityFrameworkCore;
using Oggio.Api.Share;
using Oggio.Application.Collections;
using Oggio.Infrastructure;

namespace Oggio.Api.Email;

/// <summary>
/// What a confirmation link leads to. <c>Name</c>, <c>Slug</c> and <c>Cadence</c> come from the address of the page alone,
/// and are null when no published collection is there.
/// </summary>
public sealed record ConfirmState(string State, string? Name, string? Slug, string? Cadence)
{
    public const string Waiting = "waiting", Confirmed = "confirmed", Expired = "expired";
}

/// <summary>What a stop link would end. <c>Slug</c> is null unless the collection is published.</summary>
public sealed record CollectionStop(string Name, string? Slug);

public enum SignupAnswer { Accepted, NoSignup, BadAddress }

/// <summary>
/// Addresses that asked for a collection's emails (L2-335). Every accepted signup is answered alike, so nobody can learn
/// whether an address is new, waiting, confirmed or has stopped all Oggio emails.
/// </summary>
/// <remarks>
/// Production grants a new table to the app by hand after its migration. While <see cref="CollectionMail.Ready"/> is
/// false nothing here reads the tables, so collections work before that is done.
/// </remarks>
public sealed class CollectionSignups(FamilyDb db, CollectionPages pages, ICollectionStore store, CollectionMail mail,
    CollectionTokens tokens, ShareStops stops, TimeProvider clock, IConfiguration config)
{
    private static readonly TimeSpan Again = TimeSpan.FromHours(24);
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    /// <summary>Whether a path carries a confirmation link, which signs a change and stays out of telemetry and caches.</summary>
    public static bool IsConfirm(PathString path) =>
        path.Value?.Trim('/').Split('/') is ["c", _, "confirm"] or ["api", "collections", _, "confirm"];

    public async Task<SignupAnswer> SignUp(string slug, string? typed, CancellationToken token)
    {
        if (!mail.Ready || await pages.Live(slug, store, token) is not { TakesSignups: true } page) return SignupAnswer.NoSignup;
        var email = typed?.Trim().ToLowerInvariant() ?? "";
        if (!ShareContacts.CanMail(email)) return SignupAnswer.BadAddress;
        if ((await stops.Stopped(Guid.Empty, [email], token)).Count > 0) return SignupAnswer.Accepted;

        var now = clock.GetUtcNow();
        var mine = db.CollectionSubscriptions.Where(x => x.CollectionId == page.Id && x.Email == email);
        var row = await mine.SingleOrDefaultAsync(token);
        if (row == null)
            db.CollectionSubscriptions.Add(row = new()
            {
                Id = Guid.NewGuid(), CollectionId = page.Id, Email = email, AddressHash = stops.Hash(email),
                SourcePage = $"{Site}/c/{page.Slug}", SignedUpTicks = now.UtcTicks, ConfirmSentTicks = now.UtcTicks
            });
        else if (row.ConfirmedTicks != null || row.ConfirmSentTicks > (now - Again).UtcTicks) return SignupAnswer.Accepted;
        else row.ConfirmSentTicks = now.UtcTicks;
        // The job sends it, so no answer waits for the mail provider.
        db.CollectionSends.Add(new()
        {
            Id = Guid.NewGuid(), SubscriptionId = row.Id, Kind = CollectionSendRow.Confirm, State = ShareState.Queued, CreatedTicks = now.UtcTicks,
            Date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Toronto).DateTime)
        });
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException)
        {
            // Two presses at once. The other one saved it.
            db.ChangeTracker.Clear();
            if (!await mine.AnyAsync(token)) throw;
        }
        return SignupAnswer.Accepted;
    }

    private string Site => config["Email:SiteUrl"] ?? "https://oggio.ca";

    /// <summary>The address of the confirm page.</summary>
    internal string Link(CollectionSubscriptionRow row, string slug) =>
        $"{Site}/c/{slug}/confirm?t=" + tokens.Confirm(row.Id, new(row.ConfirmSentTicks, TimeSpan.Zero));

    /// <summary>What the confirm page shows. It changes nothing, so a mail scanner subscribes nobody (L2-335 criterion 10).</summary>
    public Task<ConfirmState> Details(string slug, string? link, CancellationToken token) => Answer(slug, link, false, token);

    /// <summary>Confirms the signup. Asking twice is the same as asking once (L2-335 criterion 11).</summary>
    public Task<ConfirmState> Confirm(string slug, string? link, CancellationToken token) => Answer(slug, link, true, token);

    private async Task<ConfirmState> Answer(string slug, string? link, bool accept, CancellationToken token)
    {
        var page = await pages.Live(slug, store, token);
        ConfirmState As(string state) => new(state, page?.Name, page?.Slug, page?.Every);
        // A link moved to another collection's address is as good as expired.
        if (!mail.Ready || page == null || tokens.ReadConfirm(link) is not { } id) return As(ConfirmState.Expired);
        var row = db.CollectionSubscriptions.Where(x => x.Id == id && x.CollectionId == page.Id);
        if (accept)
        {
            long? now = clock.GetUtcNow().UtcTicks;
            await row.Where(x => x.ConfirmedTicks == null).ExecuteUpdateAsync(set => set.SetProperty(x => x.ConfirmedTicks, now), token);
        }
        return await row.AsNoTracking().Select(x => new { Confirmed = x.ConfirmedTicks != null }).SingleOrDefaultAsync(token) is { } found
            ? As(found.Confirmed ? ConfirmState.Confirmed : ConfirmState.Waiting)
            : As(ConfirmState.Expired);
    }

    /// <summary>
    /// What a stop link would end, or null when there is nothing left to name. It changes nothing (L2-338 criterion 3),
    /// and works whether or not emails can go out now.
    /// </summary>
    public async Task<CollectionStop?> Stopping(Guid subscription, CancellationToken token)
    {
        if (await db.CollectionSubscriptions.AsNoTracking().Where(x => x.Id == subscription).Select(x => (Guid?)x.CollectionId)
            .SingleOrDefaultAsync(token) is not { } collection) return null;
        if (await pages.Live(collection, store, token) is { } page) return new(page.Name, page.Slug);
        return (await store.Read(token)).Collections.FirstOrDefault(item => item.Id == collection) is { } unpublished
            ? new(unpublished.Draft.Name, null) : null;
    }

    /// <summary>Deletes the address, and with it any email still waiting. Asking twice is harmless (L2-338 criterion 4).</summary>
    public Task Stop(Guid subscription, CancellationToken token) =>
        db.CollectionSubscriptions.Where(x => x.Id == subscription).ExecuteDeleteAsync(token);

    /// <summary>
    /// Deletes every address that was not confirmed in time, with its emails (L2-335 criterion 13), and any that signed
    /// up while its collection was being deleted.
    /// </summary>
    internal async Task Sweep(CancellationToken token)
    {
        var old = (clock.GetUtcNow() - CollectionTokens.Life).UtcTicks;
        await db.CollectionSubscriptions.Where(x => x.ConfirmedTicks == null && x.ConfirmSentTicks <= old).ExecuteDeleteAsync(token);
        if (await store.Revision(token) == null) return;
        Guid[] known = [.. (await store.Read(token)).Collections.Select(item => item.Id)];
        await db.CollectionSubscriptions.Where(x => !known.Contains(x.CollectionId)).ExecuteDeleteAsync(token);
        await db.CollectionMembers.Where(x => !known.Contains(x.CollectionId)).ExecuteDeleteAsync(token);
        await db.CollectionMailings.Where(x => !known.Contains(x.CollectionId)).ExecuteDeleteAsync(token);
    }

    /// <summary>Confirmed addresses of each collection, and how many joined since a moment. None while emails can't go out.</summary>
    internal async Task<Dictionary<Guid, (int All, int Since)>> Count(DateTimeOffset since, CancellationToken token)
    {
        if (!mail.Ready) return [];
        var from = since.UtcTicks;
        return (await db.CollectionSubscriptions.Where(x => x.ConfirmedTicks != null).GroupBy(x => x.CollectionId)
            .Select(x => new { x.Key, All = x.Count(), Since = x.Count(y => y.ConfirmedTicks >= from) }).ToListAsync(token))
            .ToDictionary(x => x.Key, x => (x.All, x.Since));
    }

    /// <summary>
    /// Deletes a collection's whole list and everything its emails kept (L2-340 criterion 3). This runs whether or not emails can go out now, because
    /// they may have been able to before.
    /// </summary>
    internal async Task DeleteList(Guid collection, CancellationToken token)
    {
        try
        {
            await db.CollectionSubscriptions.Where(x => x.CollectionId == collection).ExecuteDeleteAsync(token);
            await db.CollectionMembers.Where(x => x.CollectionId == collection).ExecuteDeleteAsync(token);
            await db.CollectionMailings.Where(x => x.CollectionId == collection).ExecuteDeleteAsync(token);
        }
        // 229: the app has never been granted the tables, so it has never stored an address.
        catch (Microsoft.Data.SqlClient.SqlException refused) when (refused.Number == 229) { }
    }
}
