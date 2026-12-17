using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Share;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

// L2-305 to L2-315: one household's personalisation. It is the household's own, so nothing here is cached.
[ApiController, Route("api/personalisation")]
public sealed class PersonalisationController(IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, ShareEventIndex index)
    : ControllerBase
{
    public sealed record Activity(string Id, string Label);

    public sealed record View(string Mode, Dictionary<string, string> Level, string[] Only, int? PriceMax,
        string[] TimesOfDay, string Setting, string Discovery, string[] MutedOrganisers, HiddenEvent[] Hidden,
        int Travel, bool CanUndo, Activity[] Activities);

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record Input(string? Mode, Dictionary<string, string>? Level, string[]? Only, int? PriceMax,
        string[]? TimesOfDay, string? Setting, string? Discovery, string[]? MutedOrganisers, int? Travel);

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record NotInterestedInput(string? EventId, string? Reason);

    public sealed record Hidden(string Message, View Personalisation);

    private static readonly Activity[] Catalogue =
        [.. Personalisation.Activities.Select(a => new Activity(a, Personalisation.Label(a)))];

    [HttpGet]
    public async Task<View> Read(CancellationToken token)
    {
        var (_, family) = await Open(token);
        return Body(family);
    }

    public sealed record Suggestion(string Title, string Detail, string? Image, string? Id);
    public sealed record Group(string Reason, int Count);
    public sealed record PreviewView(int Count, Suggestion[] Suggestions, Group[] Excluded);

    // L2-316. Send the actual picks, but only aggregate reasons for otherwise eligible events.
    [HttpGet("preview")]
    public async Task<PreviewView> Preview([FromServices] MediatR.ISender bus, [FromServices] Catalog catalog,
        CancellationToken token)
    {
        var (id, family) = await Open(token);
        var today = await bus.Send(new GetToday(id), token);
        var now = clock.GetUtcNow();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        var baseline = family with { Answers = WithTravel(family, 60), Personalisation = null };
        var options = Schedule.Options(baseline, await listings.Read(token), travel, now, 1, catalog, listings.IsMerged).Single();
        var limit = family.TravelLimit();
        var personal = family.Personal;
        var reasons = options.Eligible.Select(x => x.Minutes > limit ? "Too far" :
            personal.Exclusion(x.Event, TimeZoneInfo.ConvertTime(x.Event.Start, zone).Hour, TodayPlan.EventIdOf(x.Event)));
        if (FilmCatalogue.Interested(baseline) || FilmCatalogue.Interested(family))
        {
            var audience = FilmCatalogue.Interested(baseline) ? baseline : family;
            var films = (await listings.Films(token))?.For(audience, today.Date, now) ?? ReviewedFilms.For(audience, today.Date);
            reasons = reasons.Concat(films.Select(f => personal.FilmExclusion(f.Id)));
        }
        var suggestions = today.Picks.Select(p => new Suggestion(p.Title, $"{p.When} · {p.Venue}", p.ImagePath, p.Id?.ToLowerInvariant()))
            .Concat(today.Films.Select(f => new Suggestion(f.Title, $"In cinemas · {f.Certificate}", f.Poster, Personalisation.FilmKey(f.Id))));
        return new(today.Picks.Length + today.Films.Length, [.. suggestions.Take(6)],
            [.. reasons.OfType<string>().CountBy(reason => reason).OrderByDescending(g => g.Value)
                .ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => new Group(g.Key, g.Value))]);
    }

    // Save as you go (L2-305). Hidden events are kept; muted organisers can only be taken away here.
    [HttpPut]
    public async Task<ActionResult<View>> Save(Input input, CancellationToken token)
    {
        var (id, family) = await Open(token);
        var current = family.Personal;
        var next = current with
        {
            Mode = input.Mode ?? current.Mode,
            Level = input.Level is { } level
                ? level.Where(x => x.Value != "neutral").ToDictionary() : current.Level,
            Only = input.Only ?? current.Only,
            PriceMax = input.PriceMax,
            TimesOfDay = input.TimesOfDay ?? current.TimesOfDay,
            Setting = input.Setting ?? current.Setting,
            Discovery = input.Discovery ?? current.Discovery,
            MutedOrganisers = input.MutedOrganisers is { } muted
                ? [.. current.MutedOrganisers.Where(muted.Contains)] : current.MutedOrganisers,
        };
        if (input.Level?.Any(x => !Personalisation.Activities.Contains(x.Key) || !Personalisation.Levels.Contains(x.Value)) == true)
            return Invalid("Choose an option.");
        if (next.Problem(current.PriceMax) is { } problem) return Invalid(problem);
        if (input.Travel is { } minutes && minutes != family.TravelLimit() && (minutes is < 5 or > 60 || minutes % 5 != 0))
            return Invalid("Choose a travel time from 5 to 60 minutes.");
        var answers = WithTravel(family, input.Travel);
        family = family with { Personalisation = next, Answers = answers, Undo = null, Today = null };
        await homes.Save(id, family, token);
        return Body(family);
    }

    public sealed record Reasons(string Title, string Venue, DateTimeOffset? Start, string? ImagePath,
        Personalisation.ReasonChoice[] Choices);

    // L2-311: what the sheet offers for one event.
    [HttpGet("reasons/{eventId}")]
    public async Task<ActionResult<Reasons>> ReasonsFor(string eventId, CancellationToken token)
    {
        var (_, family) = await Open(token);
        var now = clock.GetUtcNow();
        if (Personalisation.FilmIdOf(eventId) is { } filmId)
            return await FindFilm(family, filmId, now, token) is { } film
                ? new Reasons(film.Title, "In cinemas", null, null, family.Personal.ReasonsForFilm())
                : NotFound();
        var item = await Find(eventId, now, token);
        if (item == null) return NotFound();
        var minutes = travel.Minutes(family.ReadyHome(), item, family.Answer("cars") == "None");
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        return new Reasons(item.Title, item.Venue, TimeZoneInfo.ConvertTime(item.Start, zone),
            item.ImagePath?.StartsWith("/images/", StringComparison.Ordinal) == true ? item.ImagePath : null,
            family.Personal.ReasonsFor(item, minutes));
    }

    // L2-311: a film on today's list, whatever the household's personalisation.
    private async Task<Film?> FindFilm(Household family, int id, DateTimeOffset now, CancellationToken token)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var films = (await listings.Films(token))?.For(family, day, now) ?? ReviewedFilms.For(family, day);
        return films.FirstOrDefault(f => f.Id == id);
    }

    private async Task<Listing?> Find(string eventId, DateTimeOffset now, CancellationToken token)
    {
        // An event page knows its suggestions by their short IDs (L2-322).
        if (eventId.Length is not (64 or Verification.ShortId)) return null;
        // A shared event can still be listed even when it no longer qualifies as a recommendation.
        if (index.Find(await listings.Upcoming(token), eventId.ToLowerInvariant()) is var (_, known) && known.Item.End > now)
            return known.Item;
        return (await listings.Read(token)).FirstOrDefault(e => e.End > now.AddDays(-1) &&
            string.Equals(TodayPlan.EventIdOf(e), eventId, StringComparison.OrdinalIgnoreCase));
    }

    // L2-311, L2-312: hide one event and learn from the reason, keeping what it replaced for Undo.
    [HttpPost("not-interested")]
    public async Task<ActionResult<Hidden>> NotInterested(NotInterestedInput input, CancellationToken token)
    {
        var reason = input.Reason ?? "once";
        if (!Personalisation.Reasons.Contains(reason)) return Invalid("Choose a reason.");
        if (input.EventId is not { Length: > 0 and <= 80 } eventId) return Invalid("Choose an event.");
        var (id, family) = await Open(token);
        var now = clock.GetUtcNow();
        if (Personalisation.FilmIdOf(eventId) is { } filmId)
        {
            if (reason is not ("once" or "activity")) return Invalid("Choose a reason.");
            if (await FindFilm(family, filmId, now, token) is not { } film) return NotFound();
            family = family with
            {
                Today = null, Undo = new(family.Personal, family.Answer("travel"), family.Today),
                Personalisation = family.Personal.NotInterestedInFilm(filmId, film.Title, reason, now),
            };
            await homes.Save(id, family, token);
            return new Hidden(reason == "activity" ? "No more films suggestions." : "Hidden. We won’t suggest it again.", Body(family));
        }
        var item = await Find(eventId, now, token);
        if (item == null) return NotFound();
        var walk = family.Answer("cars") == "None";
        var minutes = travel.Minutes(family.ReadyHome(), item, walk);
        if (!family.Personal.ReasonsFor(item, minutes).Any(choice => choice.Id == reason))
            return Invalid("Choose a reason.");
        var (next, limit) = family.Personal.NotInterested(Verification.EventId(item), item, minutes, family.TravelLimit(), reason, now);
        family = family with
        {
            Today = null, Undo = new(family.Personal, family.Answer("travel"), family.Today),
            Personalisation = next,
            Answers = WithTravel(family, limit),
        };
        await homes.Save(id, family, token);
        var kinds = Personalisation.ActivitiesOf(item);
        var message = reason switch
        {
            "activity" when kinds.Length > 0 =>
                $"No more {string.Join(" or ", kinds.Select(k => Personalisation.Label(k).ToLowerInvariant()))} suggestions.",
            "organiser" => $"Muted {Personalisation.OrganiserOf(item)}.",
            "once" => "Hidden. We won’t suggest it again.",
            _ => "Hidden, and your picks are updated."
        };
        return new Hidden(message, Body(family));
    }

    [HttpPost("undo")]
    public async Task<ActionResult<View>> Undo(CancellationToken token)
    {
        var (id, family) = await Open(token);
        if (family.Undo is not { } undo) return Conflict();
        var answers = new Dictionary<string, string[]>(family.Answers);
        if (undo.Travel is { } travelAnswer) answers["travel"] = [travelAnswer];
        else answers.Remove("travel");
        family = family with { Personalisation = undo.Before, Answers = answers, Undo = null, Today = undo.Today };
        await homes.Save(id, family, token);
        return Body(family);
    }

    // L2-313: bring one hidden event back.
    [HttpDelete("hidden/{eventId}")]
    public async Task<ActionResult<View>> BringBack(string eventId, CancellationToken token)
    {
        var (id, family) = await Open(token);
        var personal = family.Personal;
        family = family with
        {
            Personalisation = personal with
            {
                Hidden = [.. personal.Hidden.Where(h => !string.Equals(h.Id, eventId, StringComparison.OrdinalIgnoreCase))]
            },
            Undo = null, Today = null
        };
        await homes.Save(id, family, token);
        return Body(family);
    }

    // L2-314: start again. Every activity goes back to neutral and everything hidden comes back.
    // The household, its travel limit and weekly plans stay as they are.
    [HttpDelete]
    public async Task<ActionResult<View>> StartAgain(CancellationToken token)
    {
        var (id, family) = await Open(token);
        family = family with { Personalisation = null, Undo = null, Today = null };
        await homes.Save(id, family, token);
        return Body(family);
    }

    private async Task<(string Id, Household Family)> Open(CancellationToken token)
    {
        HttpContext.Response.Headers.CacheControl = "private, no-store";
        var id = HttpContext.Require();
        var family = await homes.Require(id, token);
        family.ReadyHome();
        return (id, family);
    }

    private static Dictionary<string, string[]> WithTravel(Household family, int? minutes)
    {
        var answers = new Dictionary<string, string[]>(family.Answers);
        if (minutes is { } value) answers["travel"] = [value.ToString(CultureInfo.InvariantCulture)];
        return answers;
    }

    private ActionResult Invalid(string detail) => Problem(statusCode: 400, detail: detail);

    private static View Body(Household family)
    {
        var p = family.Personal;
        return new(p.Mode, p.Level, p.Only, p.PriceMax, p.TimesOfDay, p.Setting, p.Discovery, p.MutedOrganisers,
            p.Hidden, family.TravelLimit(), family.Undo != null, Catalogue);
    }
}
