using System.Globalization;
using System.Net;
using System.Text.Json;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class ClassCalendar
{
    // The Events Calendar may publish one ticket page without the venue
    // and age band. Never infer those from a generic site-wide audience.
    private DateTimeOffset? TicketWindow(IDocument page, ClassLink card, string zone)
    {
        if (page.QuerySelectorAll("script[type='application/ld+json']") is not [var script]) return null;
        try
        {
            using var json = JsonDocument.Parse(script.TextContent, new() { AllowDuplicateProperties = false });
            var data = json.RootElement;
            if (data.ValueKind != JsonValueKind.Array || data.GetArrayLength() != 1) return null;
            var entry = data[0];
            if (entry.Field("@type") != "Event" || entry.Field("url") != card.Url.AbsoluteUri ||
                WebUtility.HtmlDecode(entry.Field("name")) != card.Slot!.Title ||
                entry.Field("eventAttendanceMode") != "https://schema.org/OfflineEventAttendanceMode" ||
                entry.Field("eventStatus") != "https://schema.org/EventScheduled" ||
                entry.Field("description") != "" ||
                entry.EnumerateObject().Any(field => field.Name.ToLowerInvariant() is
                    "location" or "audience" or "typicalagerange" or "isaccessibleforfree" or "eventschedule") ||
                !entry.Instant("startDate", out var start) || !entry.Instant("endDate", out var end) ||
                !start.EqualsExact(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(card.When.Start, zone)) ||
                !end.EqualsExact(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(card.When.End, zone)) ||
                !entry.TryGetProperty("offers", out var offers) || offers.ValueKind != JsonValueKind.Array ||
                offers.GetArrayLength() != 1) return null;
            var offer = offers[0];
            var now = (clock ?? TimeProvider.System).GetUtcNow();
            if (offer.Field("@type") != "Offer" || offer.Field("url") != card.Url.AbsoluteUri ||
                offer.Field("availability") is not ("InStock" or "https://schema.org/InStock") ||
                offer.Field("priceCurrency") != "CAD" ||
                !decimal.TryParse(offer.Field("price"), NumberStyles.AllowDecimalPoint, English, out var price) ||
                price != card.Ticket.Amount || !offer.Instant("validFrom", out var opens) || opens > now ||
                !offer.Instant("validThrough", out var closes) || closes <= now || closes > start) return null;
            return closes;
        }
        catch (JsonException) { return null; }
    }

    private static bool PublishedPrice(IElement row, string selector, decimal expected) =>
        row.QuerySelectorAll(selector) is [var cost] && Visible(cost) &&
        TicketPrices.Read(WordsIn(cost).Replace("$ ", "$", StringComparison.Ordinal)) is
            { Minimum: var low, Maximum: var high, Extras: null } && low == expected && high == expected;

    private static bool PublishedTime(IElement item, ClassLink card, string zone)
    {
        var when = card.When;
        var day = when.Day.ToString("yyyy-MM-dd", English);
        if (item.QuerySelectorAll(".tribe-events-start-date") is not [var date] || !Visible(date) ||
            date.GetAttribute("title") != day || item.QuerySelectorAll(".tribe-events-start-time") is not [var hours] ||
            !Visible(hours) || hours.GetAttribute("title") != day || !Hours(WordsIn(hours), when, zone) ||
            item.QuerySelectorAll(".tribe-events-schedule") is not [var schedule] || !Visible(schedule) ||
            !PublishedPrice(schedule, ".tribe-events-cost", card.Ticket.Amount) ||
            schedule.QuerySelectorAll(".tribe-event-date-start") is not [var header] || !Visible(header) ||
            schedule.QuerySelectorAll(".tribe-event-time") is not [var finish] || !Visible(finish)) return false;
        var label = WordsIn(date);
        var parts = WordsIn(header).Split(" @ ", StringSplitOptions.None);
        return (label == when.Day.ToString("MMMM d", English) || label == when.Day.ToString("MMMM d, yyyy", English)) &&
            parts.Length == 2 && parts[0] == label &&
            Hours($"{parts[1]} - {WordsIn(finish)}", when, zone);
    }

    private IEnumerable<Listing> FeaturedSession(Source detail, ClassLink card, string content)
    {
        using var page = CalendarIndex.Canonical(content, detail.Url);
        if (card.Topics == null || page.QuerySelectorAll(".tribe-events-single") is not [var item] || !Visible(item)) return [];
        var evidence = WordsIn(item);
        if (AgeLimited(evidence) || !InPerson(evidence, card.VenueKey) ||
            item.QuerySelectorAll("h1") is not [var title] || !Visible(title) || WordsIn(title) != card.Slot!.Title ||
            item.QuerySelectorAll(".tribe-events-single-event-description") is not [var description] ||
            WordsIn(description).Length > 0 || item.QuerySelector(".tribe-events-meta-group-venue") != null ||
            !PublishedTime(item, card, detail.Zone) ||
            !PublishedPrice(item, ".tribe-events-event-cost", card.Ticket.Amount) ||
            item.QuerySelectorAll(".tribe-tickets__tickets-item") is not [var ticket] || !Visible(ticket) ||
            !PublishedPrice(ticket, ".tribe-tickets__tickets-item-extra-price", card.Ticket.Amount) ||
            ticket.QuerySelectorAll(".tribe-tickets__tickets-item-extra-available") is not [var stock] || !Visible(stock) ||
            WordsIn(stock).Split(' ') is not [var count, "available"] ||
            !int.TryParse(count, NumberStyles.None, English, out var left) || left < 1 ||
            TicketWindow(page, card, detail.Zone) is not { } deadline ||
            Facts.Make(detail, card.Slot.Title, card.VenueKey, detail.Url.AbsoluteUri, card.When.Start,
                card.When.End, min: card.Ticket.Minimum, max: card.Ticket.Maximum) is not { } listing) return [];
        return [listing with
        {
            // Search-only activities must survive removal of temporary tags.
            Category = string.Join(", ", card.Topics.Prepend("Workshop")),
            Audience = $"Ages {listing.MinAge}–{listing.MaxAge}",
            ChildRequired = true, Tags = card.Topics, RegisterBy = deadline,
            TicketQuote = new(card.Ticket.Amount, card.Ticket.Amount, "per child")
        }];
    }
}
