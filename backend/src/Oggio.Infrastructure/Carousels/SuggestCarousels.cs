using Microsoft.Extensions.Logging;
using Oggio.Application;
using Oggio.Application.Carousels;
using Oggio.Domain;

namespace Oggio.Infrastructure.Carousels;

public sealed record SuggestionRun(bool Available, int Added, int Dropped, int Removed, int Calls);

// Asks the model for hand-picked carousels from the coming 14 days, nightly and when an admin asks (L2-147).
public sealed class SuggestCarousels(SuggestionStore store, CarouselAdvisor advisor, IListings listings,
    IScores scores, TimeProvider clock, ILogger<SuggestCarousels> logger)
{
    public const int Waiting = 5;
    public static readonly TimeSpan Window = TimeSpan.FromDays(14), Kept = TimeSpan.FromDays(7),
        Remembered = TimeSpan.FromDays(30);

    // Published events that have not started, soonest first.
    public async Task<CarouselFacts[]> Upcoming(CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var open = (await listings.Read(token))
            .Where(item => item.Start >= now && item.VerifiedAt != null && item.StartConflict == null)
            .DistinctBy(Verification.EventId).ToArray();
        var found = await scores.Read(open.Select(Verification.EventId), token);
        return [.. open.Select(item => CarouselFacts.From(item, found.GetValueOrDefault(Verification.EventId(item))?.Number))
            .OrderBy(fact => fact.Start).ThenBy(fact => fact.Id, StringComparer.Ordinal)];
    }

    public static CarouselFacts[] Soon(CarouselFacts[] upcoming, DateTimeOffset now) =>
        [.. upcoming.Where(fact => fact.Start < now + Window)];

    // The step after discovery and scoring. Its failure is logged and fails neither (L2-151 criterion 6).
    public async Task<SuggestionRun?> Nightly(CancellationToken token)
    {
        try { return await Run(nightly: true, token); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            logger.LogWarning("Carousel suggestions failed: {Kind}.", error.GetType().Name);
            return null;
        }
    }

    // The nightly run also clears what is stale. An admin's request leaves waiting suggestions as they are.
    public async Task<SuggestionRun> Run(bool nightly, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var upcoming = await Upcoming(token);
        var open = upcoming.Select(fact => fact.Id).ToHashSet(StringComparer.Ordinal);
        var removed = 0;
        void Clear(SuggestionBook book)
        {
            if (!nightly) return;
            removed = book.Suggestions.RemoveAll(item => now - item.At > Kept ||
                item.Events.Count(e => open.Contains(e.Id)) < CarouselAdvisor.FewestEvents);
            book.Dismissed.RemoveAll(item => now - item.At > Remembered);
        }

        var before = await store.Read(token);
        Clear(before);
        var covered = (await store.Covered(token)).Concat(before.Suggestions.Select(item => item.Theme)).ToArray();
        var dismissed = before.Dismissed.Where(item => now - item.At <= Remembered)
            .Select(item => item.Suggestion.Theme).ToArray();
        var advice = await advisor.Propose(Soon(upcoming, now), covered, dismissed,
            Waiting - before.Suggestions.Count, token);

        var added = 0;
        if (nightly || advice.Proposals.Length > 0)
            await store.Change(book =>
            {
                Clear(book);
                added = 0;
                foreach (var proposal in advice.Proposals)
                {
                    var theme = new Theme(proposal.Title, [.. proposal.Events.Select(e => e.Id)]);
                    // Someone else may have filled the list while the model was thinking.
                    if (book.Suggestions.Count >= Waiting ||
                        book.Suggestions.Any(item => CarouselAdvisor.Same(theme, item.Theme))) continue;
                    book.Suggestions.Add(new(Guid.NewGuid(), proposal.Title, proposal.Note, proposal.Size,
                        proposal.Reason, proposal.Events, now));
                    added++;
                }
            }, token);

        // Counts alone: no event text, titles or reasons (L2-103).
        logger.LogInformation("Carousel suggestions: {Made} made, {Dropped} dropped, {Failed} failed, " +
            "{Removed} removed, {Calls} model calls.", added, advice.Dropped,
            advice.Available ? 0 : 1, removed, advice.Calls);
        return new(advice.Available, added, advice.Dropped, removed, advice.Calls);
    }
}
