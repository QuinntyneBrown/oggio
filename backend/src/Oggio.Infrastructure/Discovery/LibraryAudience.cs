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
            "Waterloo" => Waterloo(title, description),
            "Cambridge" => Cambridge(title),
            "Ajax" => Ajax(title),
            "Middlesex" => Middlesex(title, description),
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
        "Technology Basics: Spreadsheets" => From(18),
        _ when title.StartsWith("Teen Meetup: ", StringComparison.Ordinal) => Children(13, 18),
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

    // These calendars can confirm an occurrence without disclosing a waitlist.
    // Keep known drop-ins and reviewed series. Do not infer availability for
    // other workshops, appointments or programs from the calendar status.
    private static LibraryAudience? Cambridge(string title) => title switch
    {
        "Knit 'n' Chat Meet-Up" or "Fibre Arts Meet-Up" or "Hespeler Knitting Circle" or
            "Ukulele Meet-Up" => From(18),
        "Ukulele Holiday Concert" => new(0, 120, false, "Everyone welcome"),
        "Santa on the Air" or "Noon Year's Eve" or "Winter Stay and Play" =>
            Children(0, 12, "Children and caregivers"),
        "Tween Crochet and Knit Drop-in" => Children(10, 13),
        _ => null
    };

    private static LibraryAudience? Ajax(string title) => title switch
    {
        "Stay Connected" or "Friendly Euchre" or "Ajax Chess Club" or "Aud Readers" or
            "Make and Mend" or "Headline Hunters" or "Biblio Banter" or "The Pageturners" => From(18),
        "Art Hive" or "Beyond Barriers Art Show Viewings" => new(0, 120, false, "All ages"),
        "EarlyON Family Music & Movement" or "EarlyON: Family Music and Movement" or
            "EarlyON Holiday Circle Time" => Children(0, 6, free: true),
        "Family Storytime + Ajax Reading Circle" => Children(3, 12),
        "Holiday LEGO" => Children(6, 12, "Children and families · check ages"),
        _ => null
    };

    private static LibraryAudience? Middlesex(string title, string description)
    {
        if (title == "Play & Learn" && description.Contains("Free drop-in program for families with children 0-6 years old", StringComparison.OrdinalIgnoreCase))
            return Children(0, 6, free: true);
        if (title == "Baby Time Program" && description.Contains("Free drop-in program for families with children 0-12 months old", StringComparison.OrdinalIgnoreCase))
            return Children(0, 1, "Birth to 12 months", free: true);
        if (title.EndsWith(" Storytime", StringComparison.Ordinal) && description.Contains("All are welcome", StringComparison.OrdinalIgnoreCase))
            return new(0, 120, false, "Everyone welcome");
        if (title is "Lego Club" or "Pursuit of Trivia" && Attendance.AllAges(description))
            return new(0, 120, false, "All ages");
        if (title is "Monday Moments" or "Knitting and Crochet Circle" &&
            description.Contains("Everyone is welcome", StringComparison.OrdinalIgnoreCase))
            return new(0, 120, false, "Everyone welcome");
        return null;
    }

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
        if (title is not ("STEAM Play" or "Preschool Exploration Station" or "Preschool Discovery Lab" or
            "Reading Wonders" or "Tween STEAM Lab" or "Tween Book Hub" or "Noon Year's Eve" or
            "Meditation Sessions" or "Meditation Mondays")) return null;
        var minimum = Minimum().Match(description);
        return minimum.Success && !Range().IsMatch(description) ? From(int.Parse(minimum.Groups[1].Value)) : Years(description);
    }

    private static LibraryAudience? Waterloo(string title, string description) => description.TrimEnd('.') switch
    {
        _ when title is "Chess Club" or "Creative Art Studio" or "Majestic Tiles (Mahjong) Club" or "Merry Musical Babies" ||
            title.StartsWith("Stuffie Sleepover", StringComparison.Ordinal) ||
            title.Contains("Appointment", StringComparison.OrdinalIgnoreCase) => null,
        "For Adults" or "For Adults and Older Adults" => From(18),
        "Everyone Welcome" => new(0, 120, false, "Everyone welcome"),
        "For babies ages birth to 18 months with a caregiver" => Children(0, 1, "Birth to 18 months"),
        _ when description.StartsWith("For ", StringComparison.Ordinal) => Years(description),
        _ => null
    };
}
