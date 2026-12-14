using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

// A detail validator is only meaningful for the same URL, parser, policy
// and index evidence. Store a digest, never page content or descriptions.
internal sealed class DetailCache(FeedSnapshot? prior)
{
    public Dictionary<string, PageValidator> Next { get; } = [];

    private static string Identity(CalendarLink link) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { link.Url.AbsoluteUri, Card = link.Evidence() })));

    public void Record(CalendarLink link, string? tag, DateTimeOffset? modified)
    {
        Next[link.Url.AbsolutePath] = new(Identity(link), tag, modified);
    }

    // A deferred page may be carried forward at its original timestamp.
    // Never keep its old performances after the published card changes.
    public bool Retain(CalendarLink link)
    {
        var path = link.Url.AbsolutePath;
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
            !details.Attempts.TryGetValue(url.AbsolutePath, out var at) || !Verification.Fresh(at, now) ||
            details.Validators?.GetValueOrDefault(url.AbsolutePath) is not { } page ||
            page.Identity != Identity(link)) return null;
        var tag = EntityTagHeaderValue.TryParse(page.Tag, out var valid) && valid.Tag != "*" ? valid.ToString() : null;
        var modified = page.Modified <= now ? page.Modified : null;
        if (tag == null && modified == null) return null;
        var listings = prior.Listings.Where(x => x.End > now && link.Matches(x) &&
            new Uri(x.Url).GetLeftPart(UriPartial.Path) == url.GetLeftPart(UriPartial.Path)).ToArray();
        return listings.Length == 0 ? null : new(url.AbsoluteUri, at, tag, modified, listings);
    }
}
