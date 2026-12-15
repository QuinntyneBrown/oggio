using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using System.Text.RegularExpressions;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class AccordionCalendar
{
    // A row can be a stage with several separate performances. Each
    // emphasized name must have its own adjacent period. The stage hours
    // give bounds, never a default time for an individual performer.
    private Listing[] Performers(IElement body, IElement subject, IElement details, DateOnly day, Source source,
        (DateTimeOffset Start, DateTimeOffset End) window, string venue, string room, bool free, string admission)
    {
        if (subject.QuerySelectorAll("b,strong") is not [var heading] || WordsIn(heading) is not { Length: > 0 } stage ||
            !WordsIn(subject).StartsWith(stage + " ", StringComparison.Ordinal) || Qualification().IsMatch(WordsIn(subject)) ||
            details.QuerySelectorAll("b,strong").FirstOrDefault()?.ParentElement is not { } parent ||
            WordsIn(details) != WordsIn(parent)) return [];
        var parts = parent.ChildNodes.Where(n => n is IElement || n is IText t && t.Data.Trim().Length > 0).ToArray();
        if (parts.Length is < 3 or > 25 || parts.Length % 2 == 0 || parts[0] is not IText intro ||
            Qualification().IsMatch(intro.Data) || !AllAges(intro.Data) ||
            !intro.Data.Contains(stage, StringComparison.OrdinalIgnoreCase)) return [];

        // An event-wide music highlight must explicitly identify this
        // stage. A named storytime on the same stage keeps its own topic.
        var music = body.QuerySelectorAll(".slide_caption").Any(c =>
            c.Closest(HiddenRow) == null && c.QuerySelector(HiddenRow) == null &&
            StageMusic().Match(WordsIn(c)) is { Success: true } match &&
            match.Groups[1].Value.Equals(stage, StringComparison.OrdinalIgnoreCase));
        var result = new List<Listing>();
        var prior = window.Start;
        for (var i = 1; i < parts.Length; i += 2)
        {
            if (parts[i] is not IElement { LocalName: "b" or "strong", ChildElementCount: 0 } performer ||
                parts[i + 1] is not IText times || WordsIn(performer) is not { Length: > 0 and <= 160 } name ||
                Qualification().IsMatch(name) ||
                Times(day, times.Data.Trim().TrimStart('-', '–').TrimEnd(',', '.').Trim(), source.Zone) is not { } set ||
                set.Start < prior || set.End > window.End ||
                Facts.Make(source, name, venue, null, set.Start, set.End, price: free ? 0 : null) is not { } item) return [];
            prior = set.End;
            var tags = topics.InFields([name]).Union(activities.InFields([name])).ToArray();
            if (tags.Length == 0 && music) tags = ["Live music"];
            result.Add(item with
            {
                Provider = source.Credit, Audience = $"{room} · {stage} · All ages · {admission}",
                Category = tags.Length > 0 ? string.Join(", ", tags) : "Live performances", Tags = tags
            });
        }
        return result.ToArray();
    }

    [GeneratedRegex(@"\A(?:(?:enjoy|catch|hear|listen to) )?live music (?:in|at|on) (?:the )?(.{1,100})\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex StageMusic();
}
