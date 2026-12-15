using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// An explicit daily programme is separate from a venue's opening hours.
// Require both the public timetable and year-round access including holidays.
public sealed partial class DailyCalendar(Catalog catalog, TimeProvider clock) : IEventAdapter
{
    public string Format => "local-daily";
    private readonly InterestMatcher topics = new(catalog.Interests, catalog.Keywords);

    [GeneratedRegex(@"\AOpen (?:7 days a week, |daily, )?(?:365 days a year|year[- ]round),? including (?:on )?(?:public )?holidays\.?\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex YearRound();

    [GeneratedRegex(@"\b(?:closed|closures?|cancell?ed|postponed|suspended|temporarily unavailable|" +
        @"no (?:daily )?(?:events?|programs?|demonstrations?)|except(?:ions?)?|special hours|weather permitting)\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ExceptionNotice();

    [GeneratedRegex(@"\A(?:accessible (?:&|and) )?(?:family[ -]friendly|all ages):?\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Families();

    [GeneratedRegex(@"\A(?:daily event|daily activity|daily program(?:me)?) at (\d{1,2}(?::\d{2})? [ap]\.?m\.?)\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Start();

    [GeneratedRegex(@"\A(?:hosts|offers|presents) (?:a |an )?(daily [\p{L}][\p{L} '&’\-]{2,72})[,.](?: |$)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Programme();

    [GeneratedRegex(@"[$€£]|\b(?:tickets?|paid|fee|charge|reservations?|registration|required|weekends?|weekdays?|" +
        @"seasonal|limited time|summer|winter|spring|fall|(?:mon|tues|wednes|thurs|fri|satur|sun)days?|\d+:[0-9]+|[ap]\.?m\.?)\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Qualified();

    private static bool Visible(IElement element) =>
        element.Closest("[hidden], [aria-hidden=true], template, del, s, strike") == null;

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var doc = CalendarIndex.Canonical(content, source.Url);
        if (source.Venues.Count != 1 || doc.Body == null)
            throw new InvalidDataException("A daily programme requires one venue.");
        var (venue, location) = source.Venues.Single();
        if (doc.QuerySelectorAll(".location-link") is not [var address] || !Visible(address) ||
            WordsIn(address) != location.Street || doc.QuerySelectorAll(".opening-info") is not [var info] ||
            info.QuerySelectorAll(".admission") is not [var admission] || !Visible(admission) ||
            info.QuerySelectorAll(".open-when") is not [var days] || !Visible(days) ||
            info.QuerySelectorAll(".time") is not [var hours] || !Visible(hours))
            throw new InvalidDataException("Missing daily venue or schedule identity.");
        var clockText = WordsIn(hours);
        while (clockText.Length > 0 && char.IsControl(clockText[^1])) clockText = clockText[..^1].TrimEnd();
        if (!YearRound().IsMatch(WordsIn(days)) ||
            !WordsIn(admission).TrimEnd('!', '.').Equals("Admission is free", StringComparison.OrdinalIgnoreCase) ||
            WorkshopHours.Hours(clockText, entireField: true) is not { } open ||
            ExceptionNotice().IsMatch(WordsIn(doc.Body)) || AgeLimited(WordsIn(info)) ||
            !doc.QuerySelectorAll("h2,h3,h4,h5").Any(h => Visible(h) && Families().IsMatch(WordsIn(h)))) yield break;

        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), source.Zone).Date);
        foreach (var row in doc.QuerySelectorAll("table.event-table tr"))
        {
            if (!Visible(row) || row.QuerySelector("[hidden], [aria-hidden=true], del, s, strike") != null ||
                row.QuerySelectorAll("td.time-slot") is not [var slot] ||
                row.QuerySelectorAll("td.event-description") is not [var description] ||
                Start().Match(WordsIn(slot)) is not { Success: true } at ||
                !TimeOnly.TryParseExact(at.Groups[1].Value.Replace(".", ""), ["h tt", "h:mm tt"],
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ||
                time < open.Open || time >= open.Close || UnavailableIn(row)) continue;
            var text = WordsIn(description);
            if (!text.StartsWith(venue + " ", StringComparison.Ordinal) || text.Length > 2048 ||
                Programme().Match(text[(venue.Length + 1)..]) is not { Success: true } match ||
                AgeLimited(text) || Qualified().IsMatch(text) || !InPerson(text, venue)) continue;
            var name = match.Groups[1].Value;
            name = char.ToUpperInvariant(name[0]) + name[1..];
            var tags = topics.InFields([text]);
            for (var offset = 0; offset < 30; offset++)
            {
                var date = first.AddDays(offset);
                DateTimeOffset? Local(TimeOnly t) =>
                    Facts.ParseDate(date.ToDateTime(t).ToString("s", CultureInfo.InvariantCulture), source.Zone);
                if (Facts.Make(source, name, venue, null, Local(time), Local(open.Close), price: 0,
                    unknownEnd: true) is { } item)
                    yield return item with { Audience = "Families", Tags = tags };
            }
        }
    }
}
