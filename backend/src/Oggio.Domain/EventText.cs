using System.Security.Cryptography;
using System.Text;

namespace Oggio.Domain;

/// <summary>
/// The public text of an event that is turned into a vector (L2-318): its title, description, venue and the venue's
/// type, activities, ages and place. Nothing about a household is ever part of it (L2-323).
/// </summary>
public static class EventText
{
    public const int DescriptionLimit = 2000;

    /// <param name="details">What staff added to the event (L2-304). Its summary and paragraphs are the description.</param>
    public static string Of(SimilarEvent one, EventDetails? details)
    {
        var item = one.Item;
        var text = new StringBuilder();
        void Line(string label, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value)) text.Append(label).Append(": ").Append(value.Trim()).Append('\n');
        }

        Line("Title", item.Title);
        var description = string.Join("\n", new[] { details?.Summary }.Concat(details?.About ?? []).Where(part => !string.IsNullOrWhiteSpace(part)));
        Line("Description", description.Length > DescriptionLimit ? description[..DescriptionLimit] : description);
        // Sources give no venue type, so the listing's category stands for it.
        Line("Venue", item.Category is { } category && !string.IsNullOrWhiteSpace(category) ? $"{item.Venue} ({category.Trim()})" : item.Venue);
        Line("Activities", string.Join(", ", one.Activities.Select(kind =>
            Personalisation.Activities.Contains(kind) ? Personalisation.Label(kind).ToLowerInvariant() : kind)));
        Line("Ages", item.MinAge > 0 || item.MaxAge < 99 ? item.MaxAge >= 99 ? $"{item.MinAge}+" : $"{item.MinAge} to {item.MaxAge}" : null);
        Line("Place", one.Place);
        return text.ToString();
    }

    /// <summary>The SHA-256 of the text, so unchanged text is never embedded again.</summary>
    public static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
