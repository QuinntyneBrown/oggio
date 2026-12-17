using Microsoft.EntityFrameworkCore;
using Oggio.Application.Events;

namespace Oggio.Api;

/// <summary>The photos with alt text that staff attached to an event, by photo ID, cover first (L2-294).</summary>
public sealed class CataloguePhotos(AdminCatalogue catalogue, IConfiguration config) : IEventPhotos
{
    public async Task<EventPhoto[]> For(string eventId, CancellationToken token)
    {
        // Before the first editor signs in there is no catalogue and no photo.
        if (!AdminServices.Configured(config)) return [];
        await catalogue.Load(token);
        return [.. catalogue.Described(eventId).Where(image => Guid.TryParse(image.Id, out _)).Select(image => new EventPhoto(image.Id, image.Alt))];
    }
}
