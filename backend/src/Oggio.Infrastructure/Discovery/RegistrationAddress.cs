using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class RegistrationCalendar
{
    // Keep exact registry keys for multi-site publishers. On a single-site
    // calendar a second, complete address can corroborate a posting typo.
    private static string? Address(Source source, string where, IDocument page)
    {
        if (source.Venues.ContainsKey(where)) return where;
        if (source.Venues.Count != 1 || where.Length > 240) return null;
        var key = source.Venues.Keys.Single();
        var known = StreetAndCode().Match(Normalize(key));
        var shown = StreetAndCode().Match(Normalize(where));
        if (!known.Success || !shown.Success || shown.Groups[1].Value != known.Groups[1].Value) return null;
        var code = known.Groups[2].Value.Replace(" ", "");
        var published = shown.Groups[2].Value.Replace(" ", "");
        if (!PostalCode().IsMatch(code)) return null;
        if (code == published) return key;
        if (PostalCode().IsMatch(published) || !Transposed(published, code)) return null;

        foreach (var paragraph in page.QuerySelectorAll("footer p, footer address"))
        {
            const string hidden = "[hidden],[aria-hidden=true],template";
            if (paragraph.Closest(hidden) != null || paragraph.QuerySelector(hidden) != null) continue;
            var parts = Normalize(Attendance.WordsIn(paragraph)).Split(',', StringSplitOptions.TrimEntries);
            if (parts is [var street, { Length: > 0 }, var postal] && street == known.Groups[1].Value &&
                postal.Replace(" ", "") == code) return key;
        }
        return null;
    }

    private static string Normalize(string address) =>
        address.Replace(". ", " ").Replace(".,", ",").ToUpperInvariant();

    private static bool Transposed(string published, string expected)
    {
        var chars = published.ToCharArray();
        for (var i = 0; i < chars.Length - 1; i++)
        {
            if (chars[i] == expected[i]) continue;
            (chars[i], chars[i + 1]) = (chars[i + 1], chars[i]);
            return chars.AsSpan().SequenceEqual(expected);
        }
        return false;
    }

    [GeneratedRegex(@"^([0-9]+ [^,]{2,200}) ([A-Z0-9]{3} ?[A-Z0-9]{3})\z")]
    private static partial Regex StreetAndCode();

    [GeneratedRegex(@"^(?:[A-Z][0-9]){3}\z")]
    private static partial Regex PostalCode();
}
