using Oggio.Application.Collections;

namespace Oggio.Api;

/// <summary>
/// What a draft still needs before families can see it (L2-330 criterion 4). The editor lists every problem at once, so
/// the first is enough here.
/// </summary>
internal static class PublishCheck
{
    /// <summary><paramref name="filled"/> says whether a carousel has any events.</summary>
    public static void Ensure(CollectionDraft draft, Func<string, bool> showing, Func<CollectionSection, bool> filled)
    {
        Needs("tagline", draft.Tagline, "Enter a tagline.");
        Needs("hero", draft.Hero?.PhotoId, "Choose a hero image.");
        Needs("alt", draft.Hero?.Alt, "Enter alt text.");
        for (var index = 0; index < draft.Sections.Length; index++)
        {
            var section = draft.Sections[index];
            void Field(string name, string value, string message) => Needs($"sections.{index}.{name}", value, message);
            switch (section.Kind)
            {
                case "carousel":
                    Field("title", section.Title, "Enter a title.");
                    if (section.Source == "query") Field("query", section.Query, "Enter a query.");
                    break;
                case "featured":
                    Field("eventId", section.EventId, "Choose an event.");
                    Field("why", section.Why, "Say why you picked it.");
                    break;
                default:
                    Field("heading", section.Heading, "Enter a heading.");
                    Field("text", section.Text, "Enter some text.");
                    break;
            }
        }
        // The page leaves out a section with nothing to show, and a signup on its own is not a page.
        if (!draft.Sections.Any(section => section.Kind switch
            {
                "text" => true,
                "featured" => showing(section.EventId),
                "carousel" => filled(section),
                _ => false
            }))
            throw new CollectionFieldException("sections", "No section shows anything yet. Choose events or add a text.");
    }

    private static void Needs(string field, string? value, string message)
    {
        if (string.IsNullOrEmpty(value)) throw new CollectionFieldException(field, message);
    }
}
