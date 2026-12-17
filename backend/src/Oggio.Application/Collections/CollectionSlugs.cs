using System.Globalization;
using System.Text;

namespace Oggio.Application.Collections;

/// <summary>Makes a collection's address from its name (L2-326). The Admin app follows the same steps as the name is typed.</summary>
public static class CollectionSlugs
{
    public const int Shortest = 3;
    public const int Longest = 60;

    /// <summary>Why the team cannot use an address they typed, or null.</summary>
    public static string? Problem(string slug) =>
        slug.Any(letter => letter is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '-')) ? "Use only a to z, 0 to 9 and hyphens."
        : slug.Length is < Shortest or > Longest ? $"Use {Shortest} to {Longest} characters."
        : slug[0] == '-' || slug[^1] == '-' ? "Start and end with a letter or number."
        : null;

    public static string From(string name)
    {
        var slug = new StringBuilder();
        foreach (var letter in name.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letter) == UnicodeCategory.NonSpacingMark) continue;
            if (letter is >= 'a' and <= 'z' or >= '0' and <= '9') slug.Append(letter);
            else if (slug.Length > 0 && slug[^1] != '-') slug.Append('-');
        }
        if (slug.Length > Longest) slug.Length = Longest;
        return slug.ToString().TrimEnd('-');
    }
}
