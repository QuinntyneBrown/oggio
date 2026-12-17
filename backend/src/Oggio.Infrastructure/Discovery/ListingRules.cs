using Oggio.Domain;
namespace Oggio.Infrastructure.Discovery;

/// <summary>
/// The facts every stored listing must satisfy. The feed store and og's event files share these, so a
/// file can never hold a listing the catalogue would reject.
/// </summary>
public static class ListingRules
{
    public static IEnumerable<(string Field, string Code)> Check(Listing item)
    {
        if (item.Title is not { Length: > 0 and <= 240 }) yield return (nameof(item.Title), "text");
        if (item.Venue is not { Length: > 0 and <= 240 }) yield return (nameof(item.Venue), "text");
        if (item.PublisherVenue is not (null or { Length: > 0 and <= 240 })) yield return (nameof(item.PublisherVenue), "text");
        if (item.RegisterBy > item.Start) yield return (nameof(item.RegisterBy), "register_after_start");
        if (item.OrganizerUrl != null && !Facts.PublicLink(item.OrganizerUrl)) yield return (nameof(item.OrganizerUrl), "link");
        if (item.Corroboration is { } evidence &&
            !(evidence.PublisherTitle?.Length is > 0 and <= 240 && Facts.PublicLink(evidence.Page)))
            yield return (nameof(item.Corroboration), "evidence");
        if (item.TicketQuote is { } cost && !(cost.Minimum > 0 && (cost.Maximum == null || cost.Maximum >= cost.Minimum) &&
                cost.Extras is null or { Length: > 0 and <= 160 }))
            yield return (nameof(item.TicketQuote), "ticket");
        if (!(item.End > item.Start && item.End - item.Start <= TimeSpan.FromDays(1))) yield return (nameof(item.End), "duration");
        if (item.Latitude is not (>= -90 and <= 90)) yield return (nameof(item.Latitude), "coordinates");
        if (item.Longitude is not (>= -180 and <= 180)) yield return (nameof(item.Longitude), "coordinates");
        if (item.MinAge < 0) yield return (nameof(item.MinAge), "ages");
        else if (item.MaxAge < item.MinAge || item.MaxAge > 120) yield return (nameof(item.MaxAge), "ages");
        if (item.Price is < 0) yield return (nameof(item.Price), "price");
        if (item.Url != "" && !Facts.PublicLink(item.Url)) yield return (nameof(item.Url), "link");
        if (item.Interests == null || item.Interests.Any(term => term == null)) yield return (nameof(item.Interests), "type");
    }

    public static bool Passes(Listing item) => !Check(item).Any();
}
