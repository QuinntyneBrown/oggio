using Oggio.Application.Collections;
using Oggio.Domain;

namespace Oggio.Api;

/// <summary>
/// Checks the sections of a page before a draft keeps them (L2-329). A problem names its section and field, such as
/// <c>sections.2.title</c>. A draft may wait for its words, so only publishing needs each one.
/// </summary>
internal static class CollectionSections
{
    private const int Most = 12;
    private const int MostShown = 30;

    /// <summary>The same list when nothing changed. <paramref name="sources"/> and <paramref name="showing"/> are what a new choice can be.</summary>
    public static CollectionSection[] Checked(CollectionSection?[]? typed, CollectionSection[] before, HashSet<string> sources, Func<string, bool> showing)
    {
        if (typed is not { Length: >= 1 and <= Most }) throw new CollectionFieldException("sections", $"A page has 1 to {Most} sections.");
        CollectionSection[] next = [.. typed.Select((section, index) => Checked(section, index, before, sources, showing))];
        if (next.Count(section => section.Kind == "signup") > 1)
            throw new CollectionFieldException("sections", "A page has one email signup at most.");
        return next.SequenceEqual(before) ? before : next;
    }

    // Only the members of its own kind are kept.
    private static CollectionSection Checked(CollectionSection? typed, int index, CollectionSection[] before, HashSet<string> sources, Func<string, bool> showing)
    {
        switch (typed?.Kind)
        {
            case "carousel":
                if (typed.Limit is < 1 or > MostShown) throw Problem("limit", $"Show 1 to {MostShown} events.");
                // One chosen before and unpublished since stays until someone changes it.
                var source = typed.Source ?? "";
                if (source is not ("self" or "query") && !sources.Contains(source) && !before.Any(x => x.Kind == "carousel" && x.Source == source))
                    throw Problem("source", "Choose a published or scheduled collection.");
                return new("carousel") { Title = Words("title", typed.Title, 40), Source = source, Query = source == "query" ? Query(typed.Query) : "", Limit = typed.Limit };
            case "text":
                return new("text") { Heading = Words("heading", typed.Heading, 60), Text = Words("text", typed.Text, 1200) };
            case "featured":
                var id = typed.EventId ?? "";
                if (id != "" && !showing(id) && !before.Any(x => x.Kind == "featured" && x.EventId == id))
                    throw Problem("eventId", "This event can’t be shown. Choose another.");
                return new("featured") { EventId = id, Why = Words("why", typed.Why, 280) };
            case "signup":
                return new("signup") { Heading = Words("heading", typed.Heading, 60), Text = Words("text", typed.Text, 200) };
            default:
                throw new CollectionFieldException("sections", "Choose a carousel, a text, a featured event or an email signup.");
        }

        CollectionFieldException Problem(string field, string message) => new($"sections.{index}.{field}", message);
        string Query(string? value)
        {
            var query = value?.Trim() ?? "";
            try
            {
                if (query.Length > 0) CollectionRule.Parse(query);
            }
            catch (RuleProblemException problem) { throw Problem("query", problem.Message); }
            return query;
        }
        string Words(string field, string? value, int longest)
        {
            var words = (value ?? "").ReplaceLineEndings("\n").Trim();
            return words.Length <= longest ? words : throw Problem(field, FormattableString.Invariant($"Use up to {longest:N0} characters."));
        }
    }
}
