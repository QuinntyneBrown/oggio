using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/carousels/event-suggestions")]
public sealed class AdminEventSuggestionsController(AdminSuggestions suggestions, SuggestionLimits limits)
    : ControllerBase
{
    public record Wording(string? Title, string? Note, string[]? Exclude);

    // Its own request too. The sheet's full list and search never wait on it.
    [HttpPost]
    public async Task<ActionResult<CarouselMatch[]>> Match(Wording request, CancellationToken token)
    {
        if (limits.Enter(User.FindFirstValue(ClaimTypes.NameIdentifier)!, "events", 5) is { } wait)
        {
            Response.Headers.RetryAfter =
                Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return Problem(statusCode: 429, detail: "Couldn’t get suggestions. You can still pick events below.");
        }
        try
        {
            return await suggestions.Match(request.Title ?? "", request.Note ?? "", request.Exclude ?? [], token);
        }
        catch (SuggestionsUnavailableException)
        {
            return Problem(statusCode: 503, detail: "Couldn’t get suggestions. You can still pick events below.");
        }
    }
}

[ApiController, Authorize, AdminWrites, Route("api/admin/carousels/suggestions")]
public sealed class AdminSuggestionsController(AdminSuggestions suggestions, SuggestionLimits limits)
    : ControllerBase
{
    [HttpGet]
    public Task<SuggestionList> List(CancellationToken token) => suggestions.List(token);

    [HttpGet("{id:guid}")]
    public Task<SuggestedCarousel> Read(Guid id, CancellationToken token) => suggestions.Read(id, token);

    // Its own request: the page does not wait on the model.
    [HttpPost]
    public async Task<ActionResult<Suggested>> Suggest(CancellationToken token)
    {
        if (limits.Enter(User.FindFirstValue(ClaimTypes.NameIdentifier)!, "carousels", 1) is { } wait)
        {
            Response.Headers.RetryAfter =
                Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return Problem(statusCode: 429, detail: "Suggest carousels can be used once a minute.");
        }
        try { return await suggestions.Suggest(token); }
        catch (SuggestionsUnavailableException)
        {
            return Problem(statusCode: 503,
                detail: "Suggestions aren’t available right now. Everything else works.");
        }
    }

    [HttpPost("{id:guid}/dismiss")]
    public Task<SuggestionList> Dismiss(Guid id, CancellationToken token) => suggestions.Dismiss(id, token);

    [HttpPost("{id:guid}/restore")]
    public Task<SuggestionList> Restore(Guid id, CancellationToken token) => suggestions.Restore(id, token);

    [HttpPost("{id:guid}/accept")]
    public async Task<ActionResult<CarouselDetail>> Accept(Guid id, CarouselDraft draft, CancellationToken token)
    {
        var detail = await suggestions.Accept(id, draft, token);
        return CreatedAtAction(nameof(AdminCarouselsController.Read), "AdminCarousels", new { id = detail.Id }, detail);
    }
}
