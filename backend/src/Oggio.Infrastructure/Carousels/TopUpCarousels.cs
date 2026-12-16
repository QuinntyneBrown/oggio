using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Oggio.Application.Carousels;

namespace Oggio.Infrastructure.Carousels;

// What the model has done for one hand-picked carousel, kept with the suggestions (L2-148).
public sealed class CarouselTopUp
{
    public List<ProposedEvent> Waiting { get; init; } = [];
    // Removed or skipped by an admin, so never proposed again for this carousel.
    public HashSet<string> Refused { get; init; } = [];
    public Dictionary<string, string> Added { get; init; } = [];
    public DateOnly? AddedOn { get; set; }

    // The admin saved the carousel with these events.
    public void Saved(IReadOnlyCollection<string> before, IReadOnlyCollection<string> after)
    {
        Refused.UnionWith(before.Except(after));
        Refused.ExceptWith(after);
        Waiting.RemoveAll(e => after.Contains(e.Id) || Refused.Contains(e.Id));
        foreach (var id in Added.Keys.Except(after).ToArray()) Added.Remove(id);
    }
}

public sealed record TopUpRun(int Proposed, int Added, int Calls);

// The nightly top-up of hand-picked carousels, after the suggestions.
public sealed class TopUpCarousels(FamilyDb db, SuggestionStore store, SuggestCarousels suggest,
    CarouselAdvisor advisor, TimeProvider clock, ILogger<TopUpCarousels> logger)
{
    public const int Most = 30, PerNight = 5;
    public const string Actor = "AI top-up";

    // As with the suggestions, a failure here is logged and fails neither discovery nor scoring.
    public async Task<TopUpRun?> Nightly(CancellationToken token)
    {
        try { return await Run(token); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            logger.LogWarning("Carousel top-ups failed: {Kind}.", error.GetType().Name);
            return null;
        }
    }

    public async Task<TopUpRun> Run(CancellationToken token)
    {
        if (!advisor.Available) return new(0, 0, 0);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        var upcoming = await suggest.Upcoming(token);
        int proposed = 0, added = 0, calls = 0;
        foreach (var carousel in await Carousels(token))
        {
            var kept = (await store.Read(token)).TopUps.GetValueOrDefault(carousel.Id) ?? new();
            var room = Most - carousel.EventIds.Length;
            if (carousel.Mode == "automatic") room = kept.AddedOn == today ? 0 : Math.Min(room, PerNight);
            else room -= kept.Waiting.Count;
            var fresh = upcoming.Where(fact => !carousel.EventIds.Contains(fact.Id) &&
                !kept.Refused.Contains(fact.Id) && kept.Waiting.All(e => e.Id != fact.Id)).ToArray();
            if (room <= 0 || fresh.Length == 0) continue;

            var advice = await advisor.Match(carousel.Title, carousel.Note, fresh, room, token);
            calls += advice.Calls;
            if (!advice.Available || advice.Events.Length == 0) continue;
            if (carousel.Mode == "automatic")
            {
                if (!await Append(carousel, advice.Events, token)) continue;
                await store.Change(book =>
                {
                    var state = book.TopUp(carousel.Id);
                    state.AddedOn = today;
                    foreach (var item in advice.Events) state.Added[item.Id] = item.Reason;
                }, token);
                added += advice.Events.Length;
            }
            else
            {
                await store.Change(book => book.TopUp(carousel.Id).Waiting.AddRange(advice.Events), token);
                proposed += advice.Events.Length;
            }
        }
        // Counts alone (L2-103).
        logger.LogInformation("Carousel top-ups: {Proposed} proposed, {Added} added, {Calls} model calls.",
            proposed, added, calls);
        return new(proposed, added, calls);
    }

    private sealed record Target(Guid Id, string Title, string Note, string Mode, string[] EventIds, int Version);

    private async Task<Target[]> Carousels(CancellationToken token)
    {
        var row = await db.AdminDocuments.AsNoTracking().SingleAsync(doc => doc.Id == "carousels", token);
        return JsonNode.Parse(row.Data)!["Carousels"]?.AsArray().Select(item => item!)
            .Where(item => (string?)item["Status"] is null or "draft" or "live" &&
                (string?)item["Draft"]!["Kind"] == "editorial" && (string?)item["Draft"]!["TopUp"] != "off")
            .Select(item => new Target(item["Id"]!.GetValue<Guid>(), (string)item["Draft"]!["Title"]!,
                (string?)item["Draft"]!["Note"] ?? "", (string?)item["Draft"]!["TopUp"] ?? "approve",
                [.. item["Draft"]!["EventIds"]!.AsArray().Select(id => (string)id!)],
                item["Draft"]!["Version"]!.GetValue<int>())).ToArray() ?? [];
    }

    // Join the end of the carousel, unless an admin saved it while the model was thinking.
    private async Task<bool> Append(Target target, ProposedEvent[] events, CancellationToken token)
    {
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == "carousels", token);
        await db.Entry(row).ReloadAsync(token);
        var book = JsonNode.Parse(row.Data)!;
        var item = book["Carousels"]!.AsArray().FirstOrDefault(x => x!["Id"]!.GetValue<Guid>() == target.Id);
        if (item == null || item["Draft"]!["Version"]!.GetValue<int>() != target.Version) return false;
        foreach (var added in events) item["Draft"]!["EventIds"]!.AsArray().Add((JsonNode)added.Id);
        item["Draft"]!["Version"] = target.Version + 1;
        var change = JsonSerializer.SerializeToNode(new
        {
            Summary = events.Length == 1 ? "1 event added by AI" : events.Length.ToString(CultureInfo.InvariantCulture) +
                " events added by AI",
            Actor,
            At = clock.GetUtcNow()
        })!;
        item["History"]!.AsArray().Add(change);
        book["Last"] = change.DeepClone();
        book["Version"] = book["Version"]!.GetValue<int>() + 1;
        row.Data = book.ToJsonString();
        row.Version = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(token);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(row).State = EntityState.Detached;
            return false;
        }
    }
}
