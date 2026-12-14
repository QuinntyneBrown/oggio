using System.Text.RegularExpressions;

namespace Oggio.Infrastructure.Discovery;

// See docs/sources.md for the programme guides. The same title can have a
// different audience in the next town. An unknown audience is never all ages.
internal sealed partial record LibraryAudience(int Min, int Max, bool ChildRequired, string Label, bool Free = false)
{
    private static LibraryAudience Children(int low, int high, string? label = null, bool free = false) =>
        new(low, high, true, label ?? $"Ages {low}–{high}", free);

    private static LibraryAudience From(int low) => new(low, 120, false, low == 18 ? "Adults" : $"Ages {low}+");

    internal static LibraryAudience? Match(string city, string title, string description)
    {
        if (title.StartsWith("CLOSED", StringComparison.OrdinalIgnoreCase) ||
            title.Contains("Virtual", StringComparison.OrdinalIgnoreCase) ||
            title.Contains("Online ", StringComparison.OrdinalIgnoreCase) ||
            title.StartsWith("WPL at ", StringComparison.OrdinalIgnoreCase)) return null;

        return city switch
        {
            "Brampton" => Brampton(title),
            "Hamilton" => Hamilton(title),
            "Oakville" => Oakville(title, description),
            "Waterloo" => Waterloo(description),
            _ => null
        };
    }

    private static LibraryAudience? Brampton(string title) => title switch
    {
        "Baby Storytime" => Children(0, 1, "Birth to 18 months"),
        "Movers and Shakers" => Children(1, 3, "18 months to 3 years"),
        "Family Storytime" or "Family Time at Mount Pleasant" or "Family Time at Four Corners" or
            "Songs & Stories at Springdale" => Children(0, 5, "Preschool and families"),
        "French Storytime" => Children(0, 6),
        "BridgeWay Family Centre: Songs and Stories" => Children(0, 6, free: true),
        "Little Engineers" => Children(3, 5),
        "LEGO® Mania" or "LEGO® Mania & Game On!" or "Game On!" => Children(6, 12, "School age"),
        "Kids Discovery Club" or "Book Bingo" or "STEM Station" => Children(6, 12),
        "Sit 'n' Stitch" or "Pride Book Club" or "English Conversation Circle" or
            "After Hours Study Hall" or "Extended After Hours Study Hall" or "Protect Yourself Online" => From(18),
        _ when title.StartsWith("Technology Basics: ", StringComparison.Ordinal) => From(18),
        _ when title.StartsWith("Teen Meetup: ", StringComparison.Ordinal) => Children(13, 18),
        _ when title.StartsWith("Maker Basics: ", StringComparison.Ordinal) &&
            title.EndsWith("(14+ years)", StringComparison.Ordinal) => From(14),
        _ => null
    };

    private static LibraryAudience? Hamilton(string title) => title switch
    {
        "Baby Storytime: Get Ready to Read" or "Baby Stay and Play" => Children(0, 2, "Birth to 24 months"),
        "Family Storytime: Get Ready to Read" or "Family Stay and Play" or "Explore and Play" or
            "Holiday Storytime" or "Noon Year's Eve Countdown" => Children(0, 5),
        "Playtime with EarlyON" => Children(0, 5, free: true),
        "Music for Babies and Toddlers" => Children(0, 3, "Babies and toddlers"),
        "LEGO Build and Play" or "Imagination Stations" or "Craft Cart" or "Board Games and Puzzles" or
            "Math Success" or "STEAM Learning Lab" => Children(6, 12),
        "Drop-In Knitting and Crochet" or "Drop-In Tech Help" => From(18),
        "Movies for Adults at Central" => From(18) with { Free = true },
        _ => null
    };

    // Limit extraction to explicit age statements, never times, grades, prices or dates.
    [GeneratedRegex(@"\bages?\s+(birth|[0-9]{1,2})\s*(?:-|–|to)\s*([0-9]{1,2})\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Range();

    private static LibraryAudience? Years(string text)
    {
        var bands = Range().Matches(text);
        if (bands.Count != 1 || text.Contains("month", StringComparison.OrdinalIgnoreCase)) return null;
        var first = bands[0].Groups[1].Value;
        var low = first.Equals("birth", StringComparison.OrdinalIgnoreCase) ? 0 : int.Parse(first);
        var high = int.Parse(bands[0].Groups[2].Value);
        return high >= low && high <= 18 ? Children(low, high) : null;
    }

    [GeneratedRegex(@"\b(1[4-8])\+\s*\.?$", RegexOptions.CultureInvariant)]
    private static partial Regex Minimum();

    private static LibraryAudience? Oakville(string title, string description)
    {
        if (title == "Family Storytime" && description.Contains("Ages 6M-5Y", StringComparison.Ordinal))
            return Children(0, 5, "6 months to 5 years");
        if (title == "Babytime" && description.Contains("0-12 months", StringComparison.Ordinal))
            return Children(0, 1, "Birth to 12 months");
        if (title == "Board Games" && Attendance.AllAges(description))
            return new(0, 120, false, "All ages", description.Contains("free board games", StringComparison.OrdinalIgnoreCase));
        if (title == "Adult Book Club") return From(18);
        var minimum = Minimum().Match(description);
        return minimum.Success && !Range().IsMatch(description) ? From(int.Parse(minimum.Groups[1].Value)) : Years(description);
    }

    private static LibraryAudience? Waterloo(string description) => description.TrimEnd('.') switch
    {
        "For Adults" or "For Adults and Older Adults" => From(18),
        "Everyone Welcome" => new(0, 120, false, "Everyone welcome"),
        "For babies ages birth to 18 months with a caregiver" => Children(0, 1, "Birth to 18 months"),
        _ when description.StartsWith("For ", StringComparison.Ordinal) => Years(description),
        _ => null
    };
}
