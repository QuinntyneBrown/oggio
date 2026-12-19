using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/carousels")]
public sealed class AdminCarouselsController(AdminCarousels carousels, AdminCatalogue catalogue,
    TimeProvider clock, Catalog catalog, ITravel travel, CollectionPages collections, CollectionSources sources, CarouselVisibility visibility, CarouselSources chosen) : ControllerBase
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

    public record Seen(int Version);
    public record Ordered(Guid[] Ids, int Version);

    [HttpPost("{id:guid}/publish")]
    public Task<ActionResult<CarouselList>> Publish(Guid id, Seen request, CancellationToken token) =>
        Change(() => carousels.Publish(id, request.Version, "Published", token));

    [HttpPost("{id:guid}/resume")]
    public Task<ActionResult<CarouselList>> Resume(Guid id, Seen request, CancellationToken token) =>
        Change(() => carousels.Publish(id, request.Version, "Resumed", token));

    [HttpPost("{id:guid}/pause")]
    public Task<ActionResult<CarouselList>> Pause(Guid id, Seen request, CancellationToken token) =>
        Change(() => carousels.Pause(id, request.Version, token));

    [HttpPut("order")]
    public Task<ActionResult<CarouselList>> Order(Ordered request, CancellationToken token) =>
        Change(() => carousels.Order(request.Ids ?? [], request.Version, token));

    [HttpDelete("{id:guid}")]
    public Task<ActionResult<CarouselList>> Delete(Guid id, [FromQuery] int version, CancellationToken token) =>
        Change(() => carousels.Delete(id, version, token));

    [HttpPost("{id:guid}/restore")]
    public Task<ActionResult<CarouselList>> Restore(Guid id, CancellationToken token) =>
        Change(() => carousels.Restore(id, token));

    private async Task<ActionResult<CarouselList>> Change(Func<Task<CarouselList>> write)
    {
        try { return await write(); }
        catch (StaleCarouselException ex) { return Problem(statusCode: 409, detail: ex.Message); }
        catch (GoneCarouselException ex) { return Problem(statusCode: 410, detail: ex.Message); }
    }

    public record Skipped(string[] EventIds);

    [HttpPost("{id:guid}/top-ups/skip")]
    public Task<CarouselDetail> Skip(Guid id, Skipped request, CancellationToken token) =>
        carousels.Skip(id, request.EventIds ?? [], token);

    [HttpGet("events")]
    public async Task<PickedEvent[]> Events([FromQuery] string? q, [FromQuery] string? from,
        CancellationToken token)
    {
        var term = q?.Trim() ?? "";
        // An editor can measure drives from a postal code. The sample household's check is unchanged.
        var origin = string.IsNullOrWhiteSpace(from) ? null
            : from.Length <= 7 && Place.Find(from, catalog) is { } place ? place
            : throw new ArgumentException("Try a Canadian postal code in an area Oggio covers.");
        bool Matches(string value) => value.Contains(term, StringComparison.OrdinalIgnoreCase);
        return [.. (await catalogue.Upcoming(token, checkSample: true, origin, includeUnderway: !visibility.Filter))
            .Where(e => Matches(e.Card.Title) || Matches(e.Card.Venue) || Matches(e.Organiser))
            .Select(e => e.Card)];
    }

    [HttpPost("preview")]
    public async Task<CarouselPreview> Preview(CarouselDraft draft, CancellationToken token)
    {
        // A preview is also requested while a field is incomplete. No draft or household data is written.
        draft = draft.Normalized();
        if (draft.Kind is not ("editorial" or "automatic" or "personal" or "collections" or "tags" or "query") || draft.Collections?.Length > 5 ||
            draft.Tags?.Length > CarouselDraft.MostTags || draft.Shows?.Length > 3 || draft.Query?.Length > CollectionRule.Longest ||
            draft.EventIds.Length > 30 || draft.EventIds.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Check the carousel kind and chosen events.");
        var filter = visibility.Filter;
        var events = await catalogue.Upcoming(token, checkSample: filter && draft.Kind is "editorial" or "collections" or "tags" or "query",
            includeUnderway: !filter);
        if (draft.Sourced) return await Sourced(draft, events, filter, token);
        if (draft.Kind == "collections")
            return CarouselPreview.Combined(draft, events,
                await collections.Events(draft.Collections!, sources, token, unlimited: !filter), filter);
        return CarouselPreview.Build(draft, events, clock.GetUtcNow(), catalog, travel, filter);
    }

    // The sample household's children are 5 and 8, so with the visibility rules on a film above PG is left out.
    private static readonly Household Sample = new(new Dictionary<string, string[]> { ["child1-age"] = ["8"], ["child2-age"] = ["5"] });
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    private async Task<CarouselPreview> Sourced(CarouselDraft draft, IReadOnlyList<CarouselEvent> events, bool filter, CancellationToken token)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Toronto).DateTime);
        CarouselSources.Found? found = null;
        if (draft.Kind == "query" ? draft.Query is { Length: > 0 } : draft.Tags is { Length: > 0 })
            try { found = await chosen.Read(draft, (film, settings) => !filter || settings.Allows(film, Sample), token); }
            catch (RuleProblemException) { }
        return CarouselPreview.Sourced(draft, events, found, today, filter);
    }
}
