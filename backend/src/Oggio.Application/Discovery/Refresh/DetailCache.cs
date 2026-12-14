using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

// A detail validator is only meaningful for the same URL, parser, policy
// and index evidence. Store a digest, never page content or descriptions.
internal sealed class DetailCache(FeedSnapshot? prior, DetailChecks checks)
{
    public const int RequestLimit = 8;
    public Dictionary<string, PageValidator> Next { get; } = [];

    private static string Identity(CalendarLink link) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { link.Url.AbsoluteUri, Card = link.Evidence() })));

    // A long index can start with the same sold-out or unrelated programmes
    // every day. Give those cards a turn in the rotation without spending
    // the priority slots on them again at each two-hour refresh.
    public CalendarLink[] Select(CalendarLink[] links, DateTimeOffset now)
    {
        if (links.Length <= RequestLimit || prior?.Details is not { } details || prior.CheckedAt > now)
            return [.. links.Take(RequestLimit)];
        var current = prior.Listings.Where(item => item.End > now)
            .Select(item => checks.Key(new Uri(item.Url))).ToHashSet();
        string Key(CalendarLink link) => checks.Key(link.Url);
        bool RecentMiss(CalendarLink link)
        {
            var key = Key(link);
            return !current.Contains(key) && details.Attempts.TryGetValue(key, out var at) && at <= now &&
                now - at < TimeSpan.FromHours(12) &&
                details.Validators?.GetValueOrDefault(key)?.Identity == Identity(link);
        }
        var priority = links.Where(link => !RecentMiss(link)).Take(RequestLimit / 2).ToArray();
        var rotate = links.ExceptBy(priority.Select(Key), Key)
            .OrderBy(link => details.Attempts.GetValueOrDefault(Key(link)));
        return [.. priority, .. rotate.Take(RequestLimit - priority.Length)];
    }

    public void Record(CalendarLink link, string? tag, DateTimeOffset? modified)
    {
        Next[checks.Key(link.Url)] = new(Identity(link), tag, modified);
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
            details.Validators?.GetValueOrDefault(checks.Key(url)) is not { } page ||
            page.Identity != Identity(link)) return null;
        var tag = EntityTagHeaderValue.TryParse(page.Tag, out var valid) && valid.Tag != "*" ? valid.ToString() : null;
        var modified = page.Modified <= now ? page.Modified : null;
        if (tag == null && modified == null) return null;
        var listings = prior.Listings.Where(x => x.End > now && link.Matches(x) &&
            checks.SamePage(url, x.Url)).ToArray();
        return listings.Length == 0 ? null : new(url.AbsoluteUri, at, tag, modified, listings);
    }
}
