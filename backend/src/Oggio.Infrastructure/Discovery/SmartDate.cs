using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalProgramAdapter
{
    // Supervision is not an age exclusion. Remove only a positive, complete
    // accompaniment clause when looking for contradictory restrictions.
    [GeneratedRegex(@"\bunder (?:the age of )?(?:1[0-8]|[1-9]) must be accompanied by an adult\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AccompaniedByAdult();

    [GeneratedRegex(@"\b(?:not (?:for )?all ages|(?:age of|ages?|between|older than|younger than|up to) \d|(?:children|youth|teen|senior)s? only|\d+ (?:months?|yrs?|years?)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RestrictedParticipants();

    [GeneratedRegex(@"\$|\b(?:fees?|charges?|donations?|paid|prices?|not free|free (?:with|for|if|when|until|to members))\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PossibleCost();

    private static IDocument ReadPublishedPage(Uri url, string html)
    {
        if (!html.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete event information.");
        var page = new HtmlParser().ParseDocument(html);
        if (!CalendarIndex.Restricted(page) && page.QuerySelectorAll("link[rel=canonical]") is [var canonical] &&
            canonical.GetAttribute("href") == url.AbsoluteUri) return page;
        page.Dispose();
        throw new InvalidDataException("Restricted or mismatched programme page.");
    }

    private static bool OpenToFamily(string evidence)
    {
        var age = AccompaniedByAdult().Replace(evidence, "");
        return !Attendance.Unavailable(evidence) && !Attendance.AgeLimited(age) &&
            !RestrictedParticipants().IsMatch(age);
    }

    // Drupal Smart Date fields. Ignore site navigation, email addresses,
    // unrelated teasers and the publisher's general recurrence description.
    public async Task<Listing[]> ReadCard(Source detail, DatedCard card, string content, Func<Uri, Task<string>> admission)
    {
        using var page = ReadPublishedPage(detail.Url, content);
        if (detail.DayCards == null ||
            page.QuerySelectorAll("article.node--type-event.node--view-mode-full") is not [var article] ||
            page.QuerySelectorAll("h1 .field--name-title") is not [var name] ||
            article.QuerySelectorAll(".field--name-field-event-date.field--type-smartdate") is not [var dates] ||
            dates.QuerySelectorAll(".start-date-wrapper .field__item") is not [var begins] ||
            dates.QuerySelectorAll(".end-date-wrapper .field__item") is not [var ends] ||
            article.QuerySelectorAll(".field--name-field-wayfinding-term .field--name-name") is not [var place] ||
            article.QuerySelectorAll(".field--name-body") is not [var description] ||
            Facts.ParseDate(Attendance.WordsIn(begins), detail.Zone) is not { } start ||
            Facts.ParseDate(Attendance.WordsIn(ends), detail.Zone) is not { } end ||
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(start, detail.Zone).Date !=
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(end, detail.Zone).Date) return [];
        var venue = Attendance.WordsIn(place);
        var title = Attendance.WordsIn(name);
        var evidence = title + " " + Attendance.WordsIn(article);
        if (!detail.Venues.ContainsKey(venue) || Attendance.Unavailable(title) || !OpenToFamily(evidence) ||
            !Attendance.InPerson(evidence, venue)) return [];

        var faq = article.QuerySelectorAll("a[href]").Where(a =>
            Attendance.WordsIn(a).Equals("FAQ", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (faq.Length > 0)
        {
            if (faq is not [var link] ||
                link.GetAttribute("rel")?.Contains("nofollow", StringComparison.OrdinalIgnoreCase) == true ||
                !Uri.TryCreate(detail.Url, link.GetAttribute("href"), out var url) ||
                !detail.DayCards.AdmissionPages.Any(u => u.AbsoluteUri == url.AbsoluteUri)) return [];
            using var guide = ReadPublishedPage(url, await admission(url));
            if (guide.QuerySelectorAll("article.node--type-page.node--view-mode-full") is not [var policy] ||
                policy.QuerySelector("h2") is not { } label) return [];
            var series = Attendance.WordsIn(label);
            var rules = Attendance.WordsIn(policy);
            if (series.Length == 0 || !title.StartsWith(series + ":", StringComparison.OrdinalIgnoreCase) ||
                !OpenToFamily(rules)) return [];
            evidence += " " + rules;
        }
        if (!Attendance.AllAges(evidence)) return [];
        var free = card.Free && !PossibleCost().IsMatch(evidence);
        if (Facts.Make(detail, title, venue, null, start, end, price: free ? 0m : null) is not { } item) return [];
        var audience = AccompaniedByAdult().IsMatch(evidence)
            ? "All ages · adult supervision required for children" : "All ages";
        var topics = activities?.InFields([title, Attendance.WordsIn(description)]) ?? [];
        return [item with
        {
            Audience = audience + " · check registration", Provider = detail.Url.IdnHost,
            Category = topics.Length == 0 ? null : string.Join(", ", topics)
        }];
    }
}
