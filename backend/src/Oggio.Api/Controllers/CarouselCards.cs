using Oggio.Domain;
using Oggio.Application.Events;
using Oggio.Infrastructure.Images;

namespace Oggio.Api.Controllers;

/// <summary>One shape for every event card of Today: the carousels (L2-140) and the Top 10 (L2-416).</summary>
internal static class CarouselCards
{
    /// <summary>The team's cover, at card size, from the event's public photo address (L2-137 criterion 3).
    /// Admin addresses are private, so an event with no described photo keeps only a picture Oggio hosts.</summary>
    public static string? Cover(AdminCatalogue catalogue, string key) =>
        catalogue.Described(key).FirstOrDefault(image => Guid.TryParse(image.Id, out _)) is { } cover
            ? $"/api/events/{EventAddress.Short(key)}/photos/{cover.Id}?w={CardPicture.Width}" : null;

    public static CarouselCard Of(string key, Listing item, int minutes, string mode, TimeZoneInfo zone, int? score,
        string? cover) =>
        new(key, item.Title, item.Venue, TimeZoneInfo.ConvertTime(item.Start, zone), minutes, mode,
            item.Price, cover ?? EventPages.Hosted(item.ImagePath), item.Url, score, item.Provider)
        { Vibes = Vibes.Of(item) };
}
