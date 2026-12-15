using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

// A detail validator is only meaningful for the same URL, parser, policy
// and index evidence. Store a digest, never page content or descriptions.
internal sealed class DetailCache(FeedSnapshot? prior, DetailChecks checks, Source source)
{
    public const int RequestLimit = 8;
    private static readonly TimeSpan ReuseWindow = TimeSpan.FromHours(6);
    public int Reused { get; private set; }
    public int SkippedEmpty { get; private set; }
    public Dictionary<string, PageValidator> Next { get; } = [];

    private static string Identity(CalendarLink link) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { link.Url.AbsoluteUri, Card = link.Evidence() })));

    private bool UndatedMenu(CalendarLink link) =>
        (source.EventMenu != null || source.DetailSuffixes is { Length: > 0 }) && link.GetType() == typeof(CalendarLink) &&
        link is { Day: null, Slot: null, DateHint: null, Series: false } && link.Url.Query.Length == 0;

    private bool Distant(CalendarLink link, DateTimeOffset now) =>
        link.CanPauseEmpty(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now.AddHours(48), source.Zone));

    // Require two successful observations. With a dated card, a nonempty
    // page that disagrees with the index is a conflict, never an empty read.
    public bool RecordEmpty(CalendarLink link, Listing[] listings)
    {
        var key = checks.Key(link.Url);
        var at = checks.Attempts[key];
        if (UndatedMenu(link))
        {
            if (listings.Any(item => item.End > at)) return false;
        }
        else if (listings.Length > 0 || !Distant(link, at)) return false;
        var page = Next[key];
        var repeated = prior?.Details is { } details &&
            details.Validators?.GetValueOrDefault(key) is { EmptyReads: 1 or 2 } previous &&
            previous.Identity == page.Identity && details.Attempts.TryGetValue(key, out var last) &&
            Verification.Fresh(last, at) && at - last >= TimeSpan.FromHours(2);
        Next[key] = page with { EmptyReads = repeated ? 2 : 1 };
        return true;
    }

    // A long index can start with the same sold-out or unrelated programmes
    // every day. Give those cards a turn in the rotation without spending
    // the priority slots on them again at each two-hour refresh.
    public CalendarLink[] Select(CalendarLink[] links, DateTimeOffset now, int limit = RequestLimit)
    {
        if (prior?.Details is not { } details || prior.CheckedAt > now)
            return [.. links.Take(limit)];
        var current = prior.Listings.Where(item => item.End > now)
            .ToLookup(item => checks.Key(new Uri(item.Url)));
        string Key(CalendarLink link) => checks.Key(link.Url);
        // Do not let a large index or an unrelated near event trigger
        // repeated downloads of every far-future performance. The current
        // index must still include exactly the same evidence. Retention
        // below keeps the original clocks and never verifies an event.
        bool NeedsVisit(CalendarLink link)
        {
            var key = Key(link);
            if (!details.Attempts.TryGetValue(key, out var at) || at > now || now - at >= ReuseWindow ||
                details.Validators?.GetValueOrDefault(key) is not { AudienceUntil: null } previous || previous.Identity != Identity(link))
                return true;
            if (!current.Contains(key))
            {
                if (previous.EmptyReads != 2 || !UndatedMenu(link) && !Distant(link, now)) return true;
                SkippedEmpty++;
                return false;
            }
            if (!link.PublishesSchedule()) return true;
            return current[key].Any(item => item.Start <= now.AddHours(48) || item.RegisterBy <= now.AddHours(48) || !link.Matches(item) ||
                !checks.SamePage(link.Url, item.Url));
        }
        var candidates = links.Where(NeedsVisit).ToArray();
        Reused = links.Length - candidates.Length - SkippedEmpty;
        if (candidates.Length <= limit) return candidates;
        bool RecentMiss(CalendarLink link)
        {
            var key = Key(link);
            return !current.Contains(key) && details.Attempts.TryGetValue(key, out var at) && at <= now &&
                now - at < TimeSpan.FromHours(12) &&
                details.Validators?.GetValueOrDefault(key)?.Identity == Identity(link);
        }
        var priority = candidates.Where(link => !RecentMiss(link)).Take(limit / 2).ToArray();
        var rotate = candidates.ExceptBy(priority.Select(Key), Key)
            .OrderBy(link => details.Attempts.GetValueOrDefault(Key(link)));
        return [.. priority, .. rotate.Take(limit - priority.Length)];
    }

    public void Record(CalendarLink link, string? tag, DateTimeOffset? modified, string? audienceDigest = null)
    {
        Next[checks.Key(link.Url)] = new(Identity(link), tag, modified) { AudienceDigest = audienceDigest };
    }

    public void NotModified(CalendarLink link)
    {
        var key = checks.Key(link.Url);
        Next[key] = prior!.Details!.Validators![key];
    }

    // One missing sidebar can borrow a recent, previously verified audience
    // for planning. This is never an HTTP revalidation or a fresh age check.
    // Drop the digest and validators, so another omission cannot extend it.
    public Listing[] EarlierAudience(CalendarLink link, string? digest)
    {
        var key = checks.Key(link.Url);
        var now = checks.Attempts[key];
        if (digest is not { Length: 64 } || prior?.Details is not { } details || prior.CheckedAt > now ||
            !details.Attempts.TryGetValue(key, out var at) || at > now || now - at >= ReuseWindow ||
            details.Validators?.GetValueOrDefault(key) is not { AudienceUntil: null } previous ||
            previous.AudienceDigest != digest || previous.Identity != Next[key].Identity) return [];
        var until = at + ReuseWindow;
        var old = prior.Listings.Where(x => x.Start > until && !(x.RegisterBy <= until) &&
            x.VerifiedAt is { } verified && verified <= now && now - verified < ReuseWindow &&
            x.Audience is { Length: > 0 } && !x.HoursUncertain && x.StartConflict == null &&
            checks.SamePage(link.Url, x.Url) && link.Matches(x)).ToArray();
        if (old.Length == 0) return [];
        var expiry = old.Min(x => x.VerifiedAt!.Value) + ReuseWindow;
        Next[key] = Next[key] with { AudienceUntil = expiry < until ? expiry : until };
        return old.Select(item => item with
        {
            VerifiedAt = null, Audience = item.Audience + " · earlier age label, confirm before booking"
        }).ToArray();
    }

    // A deferred page may be carried forward at its original timestamp.
    // Never keep its old performances after the published card changes.
    public bool Retain(CalendarLink link)
    {
        var path = checks.Key(link.Url);
        if (prior?.Details?.Validators?.GetValueOrDefault(path) is not { } page)
            return link.GetType() == typeof(CalendarLink);
        if (page.Identity != Identity(link)) return false;
        Next[path] = page;
        return true;
    }

    public FeedSnapshot? Conditional(CalendarLink link, DateTimeOffset now)
    {
        var url = link.Url;
        if (prior?.Details is not { } details || prior.CheckedAt > now ||
            !details.Attempts.TryGetValue(checks.Key(url), out var at) || !Verification.Fresh(at, now) ||
            details.Validators?.GetValueOrDefault(checks.Key(url)) is not { AudienceUntil: null } page ||
            page.Identity != Identity(link)) return null;
        var tag = EntityTagHeaderValue.TryParse(page.Tag, out var valid) && valid.Tag != "*" ? valid.ToString() : null;
        var modified = page.Modified <= now ? page.Modified : null;
        if (tag == null && modified == null) return null;
        var listings = prior.Listings.Where(x => x.End > now && link.Matches(x) &&
            checks.SamePage(url, x.Url)).ToArray();
        return listings.Length == 0 ? null : new(url.AbsoluteUri, at, tag, modified, listings);
    }
}
