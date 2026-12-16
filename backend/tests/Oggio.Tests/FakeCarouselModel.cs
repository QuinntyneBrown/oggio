using System.Text.Json;
using Oggio.Application.Carousels;
using Oggio.Domain;

namespace Oggio.Tests;

// A deterministic stand-in for the language model. It answers with whatever the test queued.
public sealed class FakeCarouselModel : ICarouselModel
{
    public bool Available { get; set; } = true;
    public Func<CancellationToken, Task<string?>> Reply { get; set; } = _ => Task.FromResult<string?>(Themes());
    public List<(IReadOnlyList<CarouselFacts> Facts, IReadOnlyList<string> Titles)> Calls { get; } = [];

    public Task<string?> Propose(IReadOnlyList<CarouselFacts> facts, IReadOnlyList<string> existingTitles,
        CancellationToken token)
    {
        Calls.Add((facts, existingTitles));
        return Reply(token);
    }

    public Func<CancellationToken, Task<string?>> Matched { get; set; } = _ => Task.FromResult<string?>(Events());
    public List<(string Title, string Note, IReadOnlyList<CarouselFacts> Facts)> Matches { get; } = [];

    public Task<string?> Match(string title, string note, IReadOnlyList<CarouselFacts> facts, CancellationToken token)
    {
        Matches.Add((title, note, facts));
        return Matched(token);
    }

    public void Fit(params Listing[] events) => Matched = _ => Task.FromResult<string?>(Events(events));

    public static string Events(params Listing[] events) => JsonSerializer.Serialize(new
    {
        events = events.Select(e => new { id = Verification.EventId(e), reason = e.Title + " fits." })
    });

    public void Answer(params object[] themes) => Reply = _ => Task.FromResult<string?>(Themes(themes));

    public static string Themes(params object[] themes) => JsonSerializer.Serialize(new { suggestions = themes });

    public static object Theme(string title, IEnumerable<Listing> events, string note = "", string size = "standard",
        string reason = "These events share a theme.") => new
    {
        title, note, size, reason,
        events = events.Select(e => new { id = Verification.EventId(e), reason = e.Title + " fits." })
    };
}
