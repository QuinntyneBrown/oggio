using System.Globalization;
using System.Text;

namespace Oggio.Application.Collections;

/// <summary>Makes a collection's address from its name (L2-326). The Admin app follows the same steps as the name is typed.</summary>
public static class CollectionSlugs
{
    public const int Shortest = 3;
    private const int Longest = 60;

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
