using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;
namespace Oggio.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class OutingsController(IMediator bus, IMemoryCache known, IScores scores, CarouselVisibility visibility) : ControllerBase
{
    [HttpGet("today")]
    public async Task<ActionResult<OutingDay>> Today(CancellationToken token)
    {
        var today = await bus.Send(new GetToday(HttpContext.Require()), token);
        // Remember only public catalogue keys, never the household or the pick details.
        // This distinguishes a withdrawn listing from an unknown identifier after a feed refresh.
        foreach (var pick in today.Picks)
            known.Set(("outing", pick.Id), true, TimeSpan.FromHours(26));
        return Ok((await Scored([today], token))[0] with { UnfilteredCarousels = !visibility.Filter });
    }

    /// <summary>L2-317: films that open in the next year, for this household's ages.</summary>
    [HttpGet("films")]
    public async Task<ActionResult<ComingFilms>> Films(CancellationToken token) =>
        Ok(await bus.Send(new GetComingFilms(HttpContext.Require()), token));

    // Days stays a string so a malformed count falls back to the default range instead of failing binding.
    [HttpGet("forecast")]
    public async Task<ActionResult<OutingDay[]>> Forecast([FromQuery] string? days, CancellationToken token) =>
        Ok(await Scored(await bus.Send(new GetForecast(HttpContext.Require(),
            int.TryParse(days, out var count) ? count : 0), token), token));

    [HttpGet("discovery")]
    public async Task<ActionResult<DiscoveryWindow>> Discover([FromQuery] string? days, CancellationToken token)
    {
        var window = await bus.Send(new GetDiscovery(HttpContext.Require(),
            int.TryParse(days, out var count) ? count : 0), token);
        var found = await scores.Read(window.Events.Select(e => e.Id), token);
        return Ok(window with
        {
            Events = [.. window.Events.Select(e => e with { Score = found.GetValueOrDefault(e.Id) ?? new(null) })]
        });
    }

    // Attached on the way out, so a kept selection shows an override or a new score at once.
    private async Task<OutingDay[]> Scored(OutingDay[] days, CancellationToken token)
    {
        static string Key(Pick pick) => pick.Id?.ToLowerInvariant() ?? "";
        var found = await scores.Read(days.SelectMany(day => day.Picks).Select(Key), token);
        return [.. days.Select(day => day with
        {
            Picks = [.. day.Picks.Select(pick => pick with { Score = found.GetValueOrDefault(Key(pick)) ?? new(null) })]
        })];
    }
}
