using System.Text;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

public interface ITeamSchedule : IEventAdapter
{
    Task<Listing[]> Games(Source source, string html, string[] topics, Func<Uri, Task<string?>> supplement);
}

internal static class TeamSchedule
{
    public const int SupplementLimit = 2;
    // The index supplies every game. Supplementary pages can identify
    // its sport, never expand the schedule or change admission rules.
    public static async Task<Listing[]> Read(Source source, ITeamSchedule board, string html, Catalog catalog,
        IFetcher fetch, CancellationToken token)
    {
        var pages = new HashSet<Uri>();
        async Task<string?> Supplement(Uri page)
        {
            token.ThrowIfCancellationRequested();
            if (pages.Count >= SupplementLimit || page is not { IsAbsoluteUri: true, IsDefaultPort: true, Scheme: "https",
                    UserInfo.Length: 0, Fragment.Length: 0, Query.Length: 0 } ||
                page.IdnHost != source.Url.IdnHost || page.Segments is not
                    ["/", "events/", "category/", _] and not ["/", "teams/", "detail/", _]) return null;
            var slug = page.Segments[^1].TrimEnd('/');
            if (slug.Length is 0 or > 180 || !slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ||
                !pages.Add(page)) return null;
            try
            {
                var download = await fetch.Read(source with { Url = page }, null, token);
                return download?.Body is { } body && Encoding.UTF8.GetByteCount(body) <= 512 * 1024 ? body : null;
            }
            catch (Exception error) when (!token.IsCancellationRequested &&
                error is HttpRequestException or InvalidDataException or OperationCanceledException)
            {
                return null;
            }
        }
        var games = await board.Games(source, html, Outings.SearchTopics.Choices(catalog), Supplement);
        token.ThrowIfCancellationRequested();
        return games;
    }
}
