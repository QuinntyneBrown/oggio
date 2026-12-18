using System.Globalization;
using System.Text.RegularExpressions;

namespace Oggio.Domain;

// The fixed rules of automatic carousels (L2-141). Admins choose one and cannot write their own.
public static class CarouselRules
{
    public static RankedOuting[] Automatic(string rule, IEnumerable<RankedOuting> today, DateTimeOffset now,
        TimeZoneInfo zone, Func<RankedOuting, int?> score, bool filter = true)
    {
        int Hour(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone).Hour;
        // A time of day that has passed leaves its row out.
        if (filter && (rule == "thisMorning" && Hour(now) >= 12 || rule == "thisAfternoon" && Hour(now) >= 17)) return [];
        var matches = today.Where(x => rule switch
        {
            "thisMorning" => Hour(x.Event.Start) < 12,
            "thisAfternoon" => Hour(x.Event.Start) is >= 12 and < 17,
            "thisEvening" => Hour(x.Event.Start) >= 17,
            "free" => x.Event.Price == 0,
            "closeToHome" => x.Minutes <= 15,
            "familyFavourites" => score(x) >= 85,
            "newOnOggio" => x.Event.FirstSeen > now.AddHours(-24),
            _ => false
        });
        return [.. matches.OrderBy(x => rule switch
        {
            "free" or "closeToHome" => x.Minutes,
            "familyFavourites" => -(double)score(x)!.Value,
            "newOnOggio" => -(double)x.Event.FirstSeen!.Value.ToUnixTimeSeconds(),
            _ => 0
        }).ThenBy(x => x.Event.Start).ThenBy(x => TodayPlan.EventIdOf(x.Event), StringComparer.Ordinal)];
    }
}

/// <param name="Position">Set when one template makes several rows, counting from one.</param>
public sealed record FilledCarousel(string Title, string Note, int? Position, RankedOuting[] Events);

// A personal carousel is a template filled from one household's answers when it asks (L2-142).
public static class PersonalCarousels
{
    private const int Fewest = 3, Pairs = 3;

    public static FilledCarousel[] Expand(string signal, string title, string note, Household family,
        IEnumerable<RankedOuting> today, FaithPreference? faith, bool filter = true)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        var ranked = today.OrderByDescending(x => x.Score).ThenBy(x => x.Event.Start)
            .ThenBy(x => TodayPlan.EventIdOf(x.Event), StringComparer.Ordinal).ToArray();
        FilledCarousel[] One(RankedOuting[] events, Dictionary<string, string> values) => filter && events.Length < Fewest ? []
            : [new(CarouselTemplate.Fill(title, values), CarouselTemplate.Fill(note, values), null, events)];

        var children = Enumerable.Range(1, 10).Select(i => "child" + i)
            .Where(id => family.Answers.ContainsKey(id + "-age")).ToArray();
        switch (signal)
        {
            case "goodFits":
                return One(ranked, []);
            case "childrenTogether" when children.Length >= 2:
                var ages = children.Select(id => int.Parse(family.Answer(id + "-age")!, CultureInfo.InvariantCulture))
                    .ToArray();
                return One([.. ranked.Where(x => x.Event.FitsAges(ages))], new()
                {
                    ["children"] = Join(children.Select(id => family.Answer(id + "-name") ?? "")),
                    ["ages"] = Join(ages.Select(age => age.ToString(CultureInfo.InvariantCulture)))
                });
            case "faith" when faith != null && family.Answer("faith") is { } choice &&
                choice is not ("No faith" or "Something else"):
                DateTime Local(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone).DateTime;
                return One([.. ranked.Where(x =>
                    faith.Adjustment(x.Event.Title, Local(x.Event.Start), Local(x.Event.Start)) > 0)],
                    new() { ["faith"] = choice });
            case "personInterest":
                return PeoplesInterests(title, note, family, ranked, children, filter);
            default:
                return [];
        }
    }

    // The best pair of each person comes before anyone's second, taking the pairs with the most events.
    private static FilledCarousel[] PeoplesInterests(string title, string note, Household family,
        RankedOuting[] ranked, string[] children, bool filter)
    {
        string[] people = ["me", "partner", .. children];
        return
        [
            .. people.SelectMany((id, order) => (family.Answers.GetValueOrDefault(id + "-interests") ?? [])
                    .Distinct()
                    .Select(interest => (id, order, interest,
                        events: ranked.Where(x => x.Event.Interests.Contains(interest)).ToArray()))
                    .Where(x => x.events.Length >= (filter ? Fewest : 1))
                    .OrderByDescending(x => x.events.Length).ThenBy(x => x.interest, StringComparer.Ordinal)
                    .Select((pair, round) => (pair, round)))
                .OrderBy(x => x.round).ThenByDescending(x => x.pair.events.Length).ThenBy(x => x.pair.order)
                .Take(filter ? Pairs : int.MaxValue)
                .Select((x, i) =>
                {
                    var you = x.pair.id == "me";
                    // The visitor reads "you love", not their own name.
                    string Own(string text) => you ? text.Replace("{name} loves", "you love") : text;
                    var values = new Dictionary<string, string>
                    {
                        ["name"] = you ? "you" : family.Answer(x.pair.id + "-name") ?? "",
                        ["interest"] = Within(x.pair.interest)
                    };
                    return new FilledCarousel(CarouselTemplate.Fill(Own(title), values),
                        CarouselTemplate.Fill(Own(note), values), i + 1, x.pair.events);
                })
        ];
    }

    // "Swimming" reads "swimming" inside a sentence. "LEGO" stays as it is.
    private static string Within(string interest) => interest.Length > 1 && char.IsLower(interest[1])
        ? char.ToLowerInvariant(interest[0]) + interest[1..] : interest;

    private static string Join(IEnumerable<string> items)
    {
        var all = items.ToArray();
        return all.Length < 2 ? string.Concat(all) : string.Join(", ", all[..^1]) + " and " + all[^1];
    }
}

public static partial class CarouselTemplate
{
    [GeneratedRegex(@"\{(name|interest|children|ages|faith|saved|when)\}")]
    private static partial Regex Placeholder();

    // One pass, so a stored value that looks like a placeholder stays as text.
    public static string Fill(string template, IReadOnlyDictionary<string, string> values) =>
        Placeholder().Replace(template, match => values.GetValueOrDefault(match.Groups[1].Value) ?? match.Value);
}
