using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api.Controllers;

/// <summary>Optional details staff add to an event (L2-303). The public event page shows each one that exists.</summary>
[ApiController, Authorize, AdminWrites, Route("api/admin/events/{eventId}/details")]
public sealed class AdminEventDetailsController(AdminCatalogue catalogue, AdminDirectory directory, EventDetailStore store) : ControllerBase
{
    public sealed record DetailsPage(string Title, string When, string Venue, string? Address, string Version, string? ChangedBy,
        DateTimeOffset? ChangedAt, IReadOnlyDictionary<string, JsonElement> Details);
    public sealed record SaveDetails(string? Version, Dictionary<string, JsonElement>? Details);

    [HttpGet]
    public async Task<DetailsPage> Read(string eventId, CancellationToken token) =>
        Page(await Event(eventId, token), await store.Read(eventId, token));

    [HttpPut]
    public async Task<ActionResult<DetailsPage>> Save(string eventId, SaveDetails request, CancellationToken token)
    {
        var item = await Event(eventId, token);
        var checkedDetails = new Dictionary<string, string>();
        foreach (var (key, value) in request.Details ?? [])
        {
            var (stored, problem) = DetailKeys.Check(key, value);
            if (problem != null) ModelState.AddModelError(key, problem);
            else if (stored != null) checkedDetails[key] = stored;
        }
        // Nothing is written unless every field is valid.
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Page(item, await store.Replace(eventId, checkedDetails, request.Version ?? "", directory.Me.Name, token));
    }

    private async Task<AdminEvent> Event(string id, CancellationToken token)
    {
        await catalogue.Load(token);
        return await catalogue.Require(id, token);
    }

    // The home page's original pick is not a stored event, so it has no page of its own.
    private static DetailsPage Page(AdminEvent item, StoredDetails stored) => new(item.Title, $"{item.Day} {item.Date} · {item.Time}",
        item.Venue, item.Id.Length == 64 ? "/e/" + EventAddress.Slug(item.Title, item.Venue, item.Id) : null,
        stored.Version, stored.ChangedBy, stored.ChangedAt, stored.Details);
}
