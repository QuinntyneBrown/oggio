using System.Globalization;
using System.Text;

namespace Oggio.Domain;

/// <summary>
/// An event's public address, <c>/e/{slug}</c> (L2-293). The slug is words for people and then the first 16
/// characters of the event's ID. Only the ID finds the event, so an old or shortened link still opens.
/// </summary>
public static class EventAddress
{
    public const int MaxWords = 80;

    public static string Slug(string title, string venue, string id)
    {
        var words = new StringBuilder();
        foreach (var letter in $"{title} {venue}".Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letter) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsAsciiLetterOrDigit(letter)) words.Append(char.ToLowerInvariant(letter));
            else if (words.Length > 0 && words[^1] != '-') words.Append('-');
        }
        if (words.Length > MaxWords) words.Length = MaxWords;
        while (words.Length > 0 && words[^1] == '-') words.Length--;
        return words.Length == 0 ? Short(id) : $"{words}-{Short(id)}";
    }

    public static string Short(string id) => id[..Verification.ShortId];

    /// <summary>The short ID at the end of a slug, or null when it has none.</summary>
    public static string? Id(string? slug)
    {
        if (slug == null || slug.Length < Verification.ShortId) return null;
        var id = slug[^Verification.ShortId..];
        var alone = slug.Length == Verification.ShortId || slug[^(Verification.ShortId + 1)] == '-';
        return alone && id.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f') ? id : null;
    }
}
