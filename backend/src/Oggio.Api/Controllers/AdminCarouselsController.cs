using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/carousels")]
public sealed class AdminCarouselsController(AdminCarousels carousels, AdminCatalogue catalogue,
    TimeProvider clock, Catalog catalog, ITravel travel) : ControllerBase
{
    [HttpGet]
    public Task<CarouselList> List(CancellationToken token) => carousels.List(token);

    [HttpGet("{id:guid}")]
    public Task<CarouselDetail> Read(Guid id, CancellationToken token) => carousels.Read(id, token);

    [HttpPost]
    public async Task<ActionResult<CarouselDetail>> Create(CarouselDraft draft, CancellationToken token)
    {
        var detail = await carousels.Save(null, draft, token);
        return CreatedAtAction(nameof(Read), new { id = detail.Id }, detail);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CarouselDetail>> Update(Guid id, CarouselDraft draft, CancellationToken token)
    {
        try { return await carousels.Save(id, draft, token); }
        catch (StaleCarouselException ex) { return Problem(statusCode: 409, detail: ex.Message); }
    }

    [HttpGet("events")]
    public async Task<PickedEvent[]> Events([FromQuery] string? q, CancellationToken token)
    {
        var term = q?.Trim() ?? "";
        bool Matches(string value) => value.Contains(term, StringComparison.OrdinalIgnoreCase);
        return [.. (await catalogue.Upcoming(token))
            .Where(e => Matches(e.Card.Title) || Matches(e.Card.Venue) || Matches(e.Organiser))
            .Select(e => e.Card)];
    }

    [HttpPost("preview")]
    public async Task<CarouselPreview> Preview(CarouselDraft draft, CancellationToken token)
    {
        // A preview is also requested while a field is incomplete. No draft or household data is written.
        draft = draft.Normalized();
        if (draft.Kind is not ("editorial" or "automatic" or "personal") ||
            draft.EventIds.Length > 30 || draft.EventIds.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Check the carousel kind and chosen events.");
        var events = await catalogue.Upcoming(token);
        return CarouselPreview.Build(draft, events, clock.GetUtcNow(), catalog, travel);
    }
}
