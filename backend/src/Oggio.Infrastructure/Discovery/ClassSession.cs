using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class ClassCalendar
{
    private static bool Hours(string text, Appointment when, string zone)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(zone);
        return WorkshopHours.Hours(text, entireField: true) is { } hours &&
            hours.Open.ToTimeSpan() == TimeZoneInfo.ConvertTime(when.Start, tz).TimeOfDay &&
            hours.Close.ToTimeSpan() == TimeZoneInfo.ConvertTime(when.End, tz).TimeOfDay;
    }

    private static bool Summary(string text, Appointment when, string venue, string street, string zone)
    {
        var date = when.Day.ToString("dddd, MMMM d, yyyy", English);
        var parts = text.Split(date + ", ", StringSplitOptions.None);
        if (parts.Length != 2 || parts[1].Split(" at " + venue + ", ", StringSplitOptions.None)
            is not [var time, var location] || !Hours(time, when, zone)) return false;
        // The preview may stop at the city, leaving the province and postal
        // code to the detailed address. Never match a mere street number.
        var address = location.Split([" (", ". "], 2, StringSplitOptions.None)[0];
        return address.Contains(',') && (street == address || street.StartsWith(address + ", ", StringComparison.Ordinal));
    }

    private static bool Stamp(JsonNode? node, DateTimeOffset expected, string zone)
    {
        if (node is not JsonValue value || !value.TryGetValue<string>(out var text) || text.Length < 20) return false;
        if (text[^5] is '+' or '-') text = text.Insert(text.Length - 2, ":");
        return text[^6] is '+' or '-' && Facts.ParseDate(text, zone) is { } actual &&
            actual.EqualsExact(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(expected, zone));
    }

    private static bool Structured(IDocument page, ClassLink card, string street, string zone)
    {
        if (SchemaAdapter.Scheduled(page).ToArray() is not [var schema] ||
            page.QuerySelectorAll("meta[property='og:site_name']") is not [var publisher] ||
            publisher.GetAttribute("content")?.Trim() is not { Length: > 0 } brand ||
            schema.Name != card.Slot!.Title + " — " + brand ||
            schema.Location["name"]?.ToString() != card.VenueKey ||
            schema.Location["address"]?.ToString().ReplaceLineEndings(", ") != street ||
            schema.Data["typicalAgeRange"] != null &&
                (schema.MinAge != card.Ticket.Minimum || schema.MaxAge != card.Ticket.Maximum) ||
            string.Equals(schema.Data["isAccessibleForFree"]?.ToString(), "true", StringComparison.OrdinalIgnoreCase) ||
            schema.Data["offers"] != null && schema.Price != card.Ticket.Amount) return false;
        return Stamp(schema.Data["startDate"], card.When.Start, zone) &&
            Stamp(schema.Data["endDate"], card.When.End, zone);
    }

    [GeneratedRegex(@"(?<=\d)(?:st|nd|rd|th)(?=, )", RegexOptions.CultureInvariant)]
    private static partial Regex Ordinal();

    public IEnumerable<Listing> Sessions(Source detail, CalendarLink link, string content)
    {
        if (link is not ClassLink { Slot: { } slot } card || card.Url != detail.Url ||
            !detail.Venues.TryGetValue(card.VenueKey, out var venue) || venue.Street == null) return [];
        if (detail.Series?.FeaturedClasses == true) return FeaturedSession(detail, card, content);
        if (card.Topics != null) return [];
        using var page = CalendarIndex.Canonical(content, detail.Url, allowEmptyBase: true);
        if (page.QuerySelectorAll("article.eventitem") is not [var item] || !Visible(item) ||
            item.QuerySelectorAll("h1.eventitem-title") is not [var title] || WordsIn(title) != slot.Title ||
            ReadTime(item, detail.Zone) != card.When || !Structured(page, card, venue.Street, detail.Zone) ||
            item.QuerySelectorAll(".eventitem-meta-address-line") is not [var name, _, ..] lines ||
            !name.ClassList.Contains("eventitem-meta-address-line--title") || WordsIn(name) != card.VenueKey ||
            string.Join(", ", lines.Skip(1).Select(WordsIn)) != venue.Street ||
            !InPerson(WordsIn(item), card.VenueKey) || Ticket(WordsIn(item)) != card.Ticket) return [];

        var fields = item.QuerySelectorAll(".sqs-html-content p").Select(WordsIn).ToArray();
        string? Field(string label) => fields.Where(p => p.StartsWith(label + ": ", StringComparison.OrdinalIgnoreCase))
            .ToArray() is [var text] ? text[(label.Length + 2)..] : null;
        if (Field("Date") is not { } date || Ordinal().Replace(date, "") != card.When.Day.ToString("dddd, MMMM d, yyyy", English) ||
            Field("Time") is not { } times || !Hours(times, card.When, detail.Zone) ||
            Field("Class") is not { Length: > 0 } topic ||
            Ticket($"Ages: {Field("Ages")} Cost: {Field("Cost")}") != card.Ticket ||
            Facts.Make(detail, slot.Title, card.VenueKey, detail.Url.AbsoluteUri, card.When.Start, card.When.End,
                min: card.Ticket.Minimum, max: card.Ticket.Maximum) is not { } listing) return [];
        var topics = activities.InFields([topic, slot.Title]);
        return [listing with
        {
            Category = string.Join(", ", topics.Prepend("Workshop")), Audience = $"Ages {listing.MinAge}–{listing.MaxAge}",
            ChildRequired = true,
            TicketQuote = new(card.Ticket.Amount, card.Ticket.Amount, "per child")
        }];
    }
}
