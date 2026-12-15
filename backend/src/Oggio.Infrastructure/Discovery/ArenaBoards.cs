using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalVenueAdapter : ITeamSchedule
{
    private sealed record Board(Uri Url, string Name, bool Team);

    private static IEnumerable<Board> Schedules(Source source, IDocument page, Listing[] games, string[] topics)
    {
        if (CalendarIndex.Restricted(page) || games.Length == 0) yield break;
        foreach (var (url, slug, anchor) in CalendarIndex.Links(page, source.Url, source.Url, "/events/category/"))
        {
            var label = Text(anchor);
            if (url.Query.Length == 0 && topics.Contains(label) &&
                slug.Equals(label.Replace(' ', '-'), StringComparison.OrdinalIgnoreCase))
                yield return new(url, label, false);
        }
        foreach (var (url, _, anchor) in CalendarIndex.Links(page, source.Url, source.Url, "/teams/detail/"))
        {
            var name = Text(anchor);
            if (url.Query.Length == 0 && name.Length is > 2 and <= 100 &&
                games.Any(g => g.Title.StartsWith(name + " vs ", StringComparison.OrdinalIgnoreCase)))
                yield return new(url, name, true);
        }
    }

    private static string? Topic(IDocument page, Board board, string[] topics)
    {
        if (page.QuerySelectorAll("h1").ToArray() is not [var heading]) return null;
        if (!board.Team) return Text(heading) == board.Name + " Events" ? board.Name : null;
        if (Text(heading) != board.Name) return null;
        var summary = Text(page.QuerySelector(".description p"));
        if (!summary.Contains(board.Name, StringComparison.OrdinalIgnoreCase) || summary.Length > 2048) return null;
        // Only accept a named sport associated with a team or league.
        var names = topics.ToDictionary(t => t, t => new[] { t + " League", t + " Club", t + " Team" });
        var matcher = new InterestMatcher(topics, names, includeName: false);
        return matcher.InFields([summary]) is [var sport] ? sport : null;
    }

    public async Task<Listing[]> Games(Source source, string html, string[] topics,
        Func<Uri, Task<string?>> supplement)
    {
        if (!html.Contains("</html>", StringComparison.OrdinalIgnoreCase) || source.AccompaniedTeamGames == null)
            throw new InvalidDataException("Missing or incomplete game calendar.");
        var parser = new HtmlParser();
        using var page = parser.ParseDocument(html);
        if (SchemaAdapter.NoIndex(page)) return [];
        if (source.SinglePage) return EventTypeGames(source, page, topics);
        var games = Arena(source, page).ToArray();
        var labels = new Dictionary<(string Url, string Title, DateTimeOffset Start), HashSet<string>>();
        var starts = games.ToLookup(game => (game.Url, game.Title), game => game.Start);
        var conflicts = new Dictionary<(string Url, string Title), ScheduleConflict>();
        foreach (var board in Schedules(source, page, games, topics).DistinctBy(x => x.Url).Take(2))
        {
            var text = await supplement(board.Url);
            if (text?.Contains("</html>", StringComparison.OrdinalIgnoreCase) != true) continue;
            using var schedule = parser.ParseDocument(text);
            if (CalendarIndex.Restricted(schedule) || schedule.QuerySelector(".eventItem.team") == null ||
                Topic(schedule, board, topics) is not { } topic) continue;
            var results = Arena(source, schedule).ToLookup(game => (game.Url, game.Title));
            foreach (var group in results)
            {
                if (group.ToArray() is not [var game]) continue;
                if (game.MinAge != 0 || board.Team &&
                    !game.Title.StartsWith(board.Name + " vs ", StringComparison.OrdinalIgnoreCase)) continue;
                if (starts[group.Key].ToArray() is [var expected] && game.Start != expected)
                {
                    conflicts.TryAdd(group.Key, new(board.Url.AbsoluteUri, game.Start));
                    continue;
                }
                var key = (game.Url, game.Title, game.Start);
                if (!labels.TryGetValue(key, out var sports)) labels[key] = sports = [];
                sports.Add(topic);
            }
        }
        return games.Select(game => conflicts.TryGetValue((game.Url, game.Title), out var alternate)
            ? game with { StartConflict = alternate } : game.MinAge == 0 &&
            labels.GetValueOrDefault((game.Url, game.Title, game.Start)) is { Count: 1 } names
                ? game with { Category = game.Category + " · " + names.Single() } : game).ToArray();
    }
}
