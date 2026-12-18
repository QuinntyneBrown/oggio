using Microsoft.EntityFrameworkCore;
using Oggio.Api.Share;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Application.Events;
using Oggio.Infrastructure;

namespace Oggio.Api.Email;

/// <summary>
/// Which events are new in each collection, and who hears of them on which day (L2-337 criteria 1 to 3 and 6). Every time
/// compared here is when a collection's events were read, so no event is told twice or missed.
/// </summary>
/// <remarks>As in <see cref="CollectionSignups"/>, nothing reads the tables while emails can't go out.</remarks>
public sealed class CollectionUpdates(FamilyDb db, CollectionPages pages, ICollectionStore store, IListings listings, IEventPhotos photos,
    IScores scores, CollectionMail mail, CollectionTokens tokens, ShareStops stops, TimeProvider clock, IConfiguration config,
    ILogger<CollectionUpdates> logger, IEventTags tags)
{
    /// <summary>How long after its time a mailing can still be planned, as for the morning email.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(1);
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    private EventSources Sources => new(listings, photos, scores, tags);

    /// <summary>Keeps when each event joined each published collection.</summary>
    internal async Task Record(CancellationToken token)
    {
        var ids = (await pages.Live(store, token)).Select(page => page.Id).ToArray();
        foreach (var found in await pages.Contents(ids, store, Sources, clock.GetUtcNow() - Fresh, token)) await Record(found, token);
        var now = clock.GetUtcNow().UtcTicks;
        await db.CollectionMembers.Where(x => x.EndsTicks <= now).ExecuteDeleteAsync(token);
    }

    private async Task Record(CollectionContents found, CancellationToken token)
    {
        var known = await db.CollectionMembers.Where(x => x.CollectionId == found.Page.Id).ToDictionaryAsync(x => x.EventId, token);
        foreach (var entry in found.Events)
            if (known.TryGetValue(entry.Id, out var row)) row.EndsTicks = entry.Item.End.UtcTicks;
            else
                db.CollectionMembers.Add(new()
                {
                    CollectionId = found.Page.Id, EventId = entry.Id, JoinedTicks = found.ReadAt.UtcTicks, EndsTicks = entry.Item.End.UtcTicks
                });
        // Another replica may record the same event first. Its time stands, and the next round adds whatever is left.
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException) { logger.LogInformation("Another server recorded the events of a collection first."); }
        finally { db.ChangeTracker.Clear(); }
    }

    /// <summary>Plans each update whose time has come: one mailing, and one email for each subscriber with something new.</summary>
    internal async Task Plan(CancellationToken token)
    {
        var now = clock.GetUtcNow();
        foreach (var page in await pages.Live(store, token))
        {
            if (!page.Emails.On) continue;
            var time = CollectionEmails.Next(page.Every, now - Patience, Toronto);
            if (time > now) continue;
            var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, Toronto).DateTime);
            // One collection's failure must not hold up the others. The next round tries it again.
            try
            {
                if (await db.CollectionMailings.AnyAsync(x => x.CollectionId == page.Id && x.Date == date, token)) continue;
                await Plan(page.Id, date, now, token);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                logger.LogWarning("A collection's update could not be planned ({Kind}). The next round will retry.", ex.GetType().Name);
            }
            finally { db.ChangeTracker.Clear(); }
        }
    }

    private async Task Plan(Guid id, DateOnly date, DateTimeOffset now, CancellationToken token)
    {
        if (await pages.Contents([id], store, Sources, now.AddTicks(-1), token) is not [var found]) return;
        await Record(found, token);
        string[] showing = [.. found.Events.Select(entry => entry.Id)];
        var newest = await db.CollectionMembers.Where(x => x.CollectionId == id && showing.Contains(x.EventId))
            .MaxAsync(x => (long?)x.JoinedTicks, token) ?? 0;
        var waiting = await db.CollectionSubscriptions.Where(x => x.CollectionId == id && x.ConfirmedTicks < newest &&
            (x.LastSentTicks == null || x.LastSentTicks < newest)).Select(x => x.Id).ToListAsync(token);
        // The words wait for an email that goes to somebody.
        var words = waiting.Count == 0 ? new(true, "") : found.Page.Emails.Without(await Used(id, token));
        db.CollectionMailings.Add(new()
        {
            CollectionId = id, Date = date, PlannedTicks = found.ReadAt.UtcTicks, Emails = waiting.Count, Headline = words.Headline,
            Intro = words.Intro, WordsTicks = words.SetAt?.UtcTicks
        });
        db.CollectionSends.AddRange(waiting.Select(subscription => new CollectionSendRow
        {
            Id = Guid.NewGuid(), SubscriptionId = subscription, Kind = CollectionSendRow.Update, Date = date, State = ShareState.Queued,
            CreatedTicks = now.UtcTicks
        }));
        // All or nothing. The key lets one replica through, and the other finds the day planned.
        await db.SaveChangesAsync(token);
        if (waiting.Count > 0) logger.LogInformation("Planned a collection's update for {Count} subscribers.", waiting.Count);
    }

    /// <summary>One update as things stand now, and when its events were read. Null when it must not go.</summary>
    internal async Task<(Mail Mail, long ReadTicks)?> Compose(CollectionSubscriptionRow row, DateOnly date, CancellationToken token)
    {
        if (await db.CollectionMailings.AsNoTracking().SingleOrDefaultAsync(x => x.CollectionId == row.CollectionId && x.Date == date, token)
            is not { } mailing) return null;
        // No earlier than the plan, which may have seen an event that this server has not.
        var after = Math.Max(mailing.PlannedTicks - 1, (clock.GetUtcNow() - Fresh).UtcTicks);
        if (await pages.Contents([row.CollectionId], store, Sources, new(after, TimeSpan.Zero), token) is not [{ Page.Emails.On: true } found]) return null;
        long since = Math.Max(row.LastSentTicks ?? 0, row.ConfirmedTicks ?? long.MaxValue), read = found.ReadAt.UtcTicks;
        var joined = await db.CollectionMembers.Where(x => x.CollectionId == row.CollectionId && x.JoinedTicks > since && x.JoinedTicks <= read)
            .Select(x => x.EventId).ToHashSetAsync(token);
        CollectionEntry[] news = [.. found.Events.Where(entry => joined.Contains(entry.Id))];
        if (news.Length == 0) return null;
        var page = found.Page;
        var site = config["Email:SiteUrl"] ?? "https://oggio.ca";
        var one = $"{site}/unsubscribe?t={tokens.Unsubscribe(row.Id)}";
        return (CollectionUpdateEmail.Build(row.Email, new(page.Name, page.Tagline, page.Slug, mailing.Headline, mailing.Intro, page.Every,
            CollectionPages.Crop(page.Hero, "email"), page.Hero.Alt, found.Events.Length, news.Length, CollectionMail.Listed(news)),
            site, one, $"{site}/unsubscribe?t={stops.Link(row.Email, Guid.Empty)}", config["Email:PostalAddress"]!.Trim()).WithStop(one), read);
    }

    /// <summary>When the headlines and intros that have gone out were written.</summary>
    internal async Task<HashSet<long>> Used(Guid collection, CancellationToken token) => !mail.Ready ? [] :
        await db.CollectionMailings.Where(x => x.CollectionId == collection && x.WordsTicks != null).Select(x => x.WordsTicks!.Value).ToHashSetAsync(token);

    /// <summary>When the last update went, and those of these events that were in the collection by then.</summary>
    internal async Task<(DateTimeOffset? Sent, HashSet<string> Told)> Last(Guid collection, CancellationToken token)
    {
        if (!mail.Ready || await db.CollectionMailings.Where(x => x.CollectionId == collection && x.Emails > 0)
            .MaxAsync(x => (long?)x.PlannedTicks, token) is not { } sent) return (null, []);
        return (new(sent, TimeSpan.Zero), await db.CollectionMembers.Where(x => x.CollectionId == collection && x.JoinedTicks <= sent)
            .Select(x => x.EventId).ToHashSetAsync(token));
    }
}
