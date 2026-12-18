using System.Text;

namespace Oggio.Domain;

/// <summary>
/// A tag is a label in staff's own words on an event, a restaurant or a film (L2-391). It is only ever text.
/// </summary>
public static class TagRules
{
    public const int Longest = 60;
    public const string Event = "event", Restaurant = "restaurant", Film = "film";
    public static readonly string[] Kinds = [Event, Restaurant, Film];

    public const string Empty = "Enter a tag.";
    public const string TooLong = "Keep a tag to 60 characters.";
    public const string Forbidden = "A tag can’t contain a comma or a line break.";

    /// <summary>The tag as it is stored: no space at either end and one space for each run of spaces.</summary>
    public static string Clean(string? text)
    {
        var tidy = new StringBuilder();
        foreach (var letter in (text ?? "").Trim(' '))
            if (letter != ' ' || (tidy.Length > 0 && tidy[^1] != ' ')) tidy.Append(letter);
        return tidy.ToString();
    }

    /// <summary>What is wrong with a cleaned tag, or null.</summary>
    public static string? Problem(string tag) =>
        tag.Any(letter => letter == ',' || char.IsControl(letter) || letter is '\u2028' or '\u2029') ? Forbidden
        : tag.Trim().Length == 0 ? Empty
        : tag.Length > Longest ? TooLong
        : null;

    /// <summary>Two tags that differ only by letter case are the same tag.</summary>
    public static string Key(string tag) => tag.ToLowerInvariant();

    /// <summary>
    /// The offered tags, cleaned, once each in the order given. With a problem, no tag is to be stored.
    /// </summary>
    public static (string[] Tags, string? Problem) Check(IEnumerable<string?> offered)
    {
        var tags = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var text in offered)
        {
            var tag = Clean(text);
            if (Problem(tag) is { } problem) return ([], problem);
            if (seen.Add(Key(tag))) tags.Add(tag);
        }
        return ([.. tags], null);
    }
}
