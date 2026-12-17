using System.Text;
using System.Text.RegularExpressions;

namespace Oggio.Api.Share;

/// <summary>
/// The words a family adds to an email that Oggio sends to someone else. They can greet and explain, and can't
/// carry an address to visit, so a share is no use for sending people anywhere Oggio didn't choose.
/// </summary>
internal static partial class ShareText
{
    public const int NameLength = 60, NoteLength = 500;

    public static string? NameProblem(string name) =>
        name.Length == 0 ? "Add a name so you know who it is."
        : name.Length > NameLength ? $"Use {NameLength} characters or fewer."
        : NotAName().IsMatch(name) || HoldsAddress(name) ? "Enter just a name." : null;

    /// <summary>The note as it is kept: no outer spaces, one kind of line break and nothing invisible but joiners.</summary>
    public static string? Note(string? note)
    {
        var kept = Invisible().Replace(note?.ReplaceLineEndings("\n") ?? "", "").Trim();
        return kept.Length == 0 ? null : kept;
    }

    public static string? NoteProblem(string? note) =>
        note == null ? null
        : note.Length > NoteLength ? $"Use {NoteLength} characters or fewer."
        : HoldsAddress(note) ? "Leave links out of your note. The event’s link is already in the email." : null;

    /// <summary>
    /// True for anything a mail app could turn into a link. Wide letters and invisible characters are read as a
    /// browser reads them. A missing space after a full stop also counts, which costs the writer one correction.
    /// </summary>
    public static bool HoldsAddress(string text) =>
        WebAddress().IsMatch(Formatting().Replace(text, "").Normalize(NormalizationForm.FormKC));

    /// <summary>A sender's name as strangers see it.</summary>
    public static string Sender(string? name) =>
        name?.Trim() is { } first && NameProblem(first) == null ? first : "A friend";

    [GeneratedRegex(@"[\p{Cc}\u2028\u2029\u200E\u200F\u202A-\u202E\u2066-\u2069<>@/\\:]")]
    private static partial Regex NotAName();

    [GeneratedRegex(@"[\p{Cc}\u2028\u2029\u200E\u200F\u202A-\u202E\u2066-\u2069-[\n]]")]
    private static partial Regex Invisible();

    [GeneratedRegex(@"[\p{Cf}\uFE00-\uFE0F]")]
    private static partial Regex Formatting();

    [GeneratedRegex(@"//|\bwww[.。｡]|[\p{L}\p{N}][.。｡](?:\p{L}{2,}|xn--)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WebAddress();
}
