using System.Text.RegularExpressions;

namespace Oggio.Domain;

// Compile the vocabulary once per calendar or local query. A phrase may not
// cross between unrelated fields. Only recognized interests leave this matcher.
public sealed partial class InterestMatcher
{
    private readonly (string Interest, string[] Phrases)[] terms;

    public InterestMatcher(IEnumerable<string> interests, IReadOnlyDictionary<string, string[]>? keywords)
    {
        terms = interests.Select(i => (i, (keywords?.GetValueOrDefault(i) ?? [])
            .Append(i).Select(Words).Where(w => w.Length > 2).Distinct().ToArray())).ToArray();
    }

    public string[] Match(Listing item)
    {
        var title = Words(item.Title);
        var category = Words(item.Category ?? "");
        var tags = item.Tags.Take(24).Where(tag => tag.Length is > 0 and <= 80).Select(Words).ToArray();
        return terms.Where(t => t.Phrases.Any(w => title.Contains(w, StringComparison.Ordinal) ||
            category.Contains(w, StringComparison.Ordinal) || tags.Any(tag => tag.Contains(w, StringComparison.Ordinal))))
            .Select(t => t.Interest).ToArray();
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex Separators();

    private static string Words(string text) =>
        " " + Separators().Replace(text.Normalize(), " ").Trim().ToUpperInvariant() + " ";
}
