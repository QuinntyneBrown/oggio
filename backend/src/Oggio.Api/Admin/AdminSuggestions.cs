using System.Collections.Concurrent;
using Oggio.Application.Carousels;
using Oggio.Infrastructure.Carousels;

namespace Oggio.Api;

public sealed record SuggestedCarousel(Guid Id, string Title, string Note, string Size, string Reason,
    PickedEvent[] Events, IReadOnlyDictionary<string, string> Reasons);
// Upcoming counts the events a request would read. Available is false when the model is switched off.
public sealed record SuggestionList(SuggestedCarousel[] Suggestions, bool Available, int Upcoming);
public sealed record Suggested(int Added, SuggestionList List);

internal sealed class SuggestionsUnavailableException() : Exception("Suggestions aren’t available right now.");

// Model calls cost money. Each admin gets a number of them a minute for each kind of request.
public sealed class SuggestionLimits(TimeProvider clock)
{
    private readonly ConcurrentDictionary<(string Admin, string Kind), Queue<DateTimeOffset>> recent = new();

    // Null lets the call through. Otherwise the wait before the next one.
    public TimeSpan? Enter(string admin, string kind, int perMinute)
    {
        var calls = recent.GetOrAdd((admin, kind), _ => new());
        lock (calls)
        {
            var now = clock.GetUtcNow();
            while (calls.TryPeek(out var at) && now - at >= TimeSpan.FromMinutes(1)) calls.Dequeue();
            if (calls.Count >= perMinute) return calls.Peek() + TimeSpan.FromMinutes(1) - now;
            calls.Enqueue(now);
            return null;
        }
    }
}

public sealed class AdminSuggestions(SuggestionStore store, SuggestCarousels run, CarouselAdvisor advisor,
    AdminCatalogue catalogue, AdminCarousels carousels, AdminDirectory directory, TimeProvider clock)
{
    public const string Origin = "Started from an AI suggestion";

    // Read from storage. No model is called while a page loads (L2-149 criterion 5).
    internal async Task<SuggestionList> List(CancellationToken token) => await List(await store.Read(token), token);

    private async Task<SuggestionList> List(SuggestionBook book, CancellationToken token)
    {
        var events = await catalogue.Upcoming(token);
        var cards = events.ToDictionary(e => e.Card.Id, e => e.Card);
        var horizon = clock.GetUtcNow() + SuggestCarousels.Window;
        return new([.. book.Suggestions.Select(item => Shown(item, cards)).OfType<SuggestedCarousel>()],
            advisor.Available, events.Count(e => e.Listing != null && e.Start < horizon));
    }

    // Events that have started or left the catalogue are left out. Under three, the suggestion waits to be cleared.
    private static SuggestedCarousel? Shown(Suggestion item, Dictionary<string, PickedEvent> cards)
    {
        var kept = item.Events.Where(e => cards.ContainsKey(e.Id)).ToArray();
        return kept.Length < CarouselAdvisor.FewestEvents ? null
            : new(item.Id, item.Title, item.Note, item.Size, item.Reason, [.. kept.Select(e => cards[e.Id])],
                kept.ToDictionary(e => e.Id, e => e.Reason));
    }

    internal async Task<SuggestedCarousel> Read(Guid id, CancellationToken token)
    {
        var item = (await store.Read(token)).Suggestions.FirstOrDefault(x => x.Id == id)
            ?? throw new KeyNotFoundException();
        var cards = (await catalogue.Upcoming(token)).ToDictionary(e => e.Card.Id, e => e.Card);
        return Shown(item, cards) ?? throw new KeyNotFoundException();
    }

    // The model has 30 seconds. Past that, or with no usable reply, nothing stored changes.
    internal async Task<Suggested> Suggest(CancellationToken token)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30), clock);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token, deadline.Token);
        SuggestionRun result;
        try { result = await run.Run(nightly: false, limit.Token); }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new SuggestionsUnavailableException();
        }
        if (!result.Available) throw new SuggestionsUnavailableException();
        return new(result.Added, await List(token));
    }

    internal async Task<SuggestionList> Dismiss(Guid id, CancellationToken token) =>
        await List(await store.Change(book =>
        {
            var index = book.Suggestions.FindIndex(x => x.Id == id);
            if (index < 0) throw new KeyNotFoundException();
            // The theme stays away for 30 days. The admin who dismissed it can bring it back.
            book.Dismissed.Add(new(book.Suggestions[index], index, directory.Me.Id, clock.GetUtcNow()));
            book.Suggestions.RemoveAt(index);
        }, token), token);

    internal async Task<SuggestionList> Restore(Guid id, CancellationToken token) =>
        await List(await store.Change(book =>
        {
            var dismissed = book.Dismissed.FirstOrDefault(x => x.Suggestion.Id == id && x.By == directory.Me.Id)
                ?? throw new KeyNotFoundException();
            book.Dismissed.Remove(dismissed);
            book.Suggestions.Insert(Math.Min(dismissed.Index, book.Suggestions.Count), dismissed.Suggestion);
        }, token), token);

    public const int Matched = 8;

    // Up to eight upcoming published events that fit this wording, best first (L2-148).
    internal async Task<CarouselMatch[]> Match(string title, string note, string[] exclude, CancellationToken token)
    {
        title = title.Trim();
        if (title.Length is < 1 or > 40 || note.Length > 80)
            throw new ArgumentException("Enter a title of 1 to 40 characters and a note of up to 80.");
        var cards = (await catalogue.Upcoming(token)).ToDictionary(e => e.Card.Id, e => e.Card);
        var facts = (await run.Upcoming(token))
            .Where(fact => cards.ContainsKey(fact.Id) && !exclude.Contains(fact.Id)).ToArray();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30), clock);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token, deadline.Token);
        var advice = await advisor.Match(title, note, facts, Matched, limit.Token);
        // Nothing usable reads the same as no reply.
        if (!advice.Available || advice.Events.Length == 0) throw new SuggestionsUnavailableException();
        return [.. advice.Events.Select(e => new CarouselMatch(cards[e.Id], e.Reason))];
    }

    // Saving makes an ordinary draft. The suggestion leaves in the same write.
    internal async Task<CarouselDetail> Accept(Guid id, CarouselDraft draft, CancellationToken token)
    {
        if (draft.Kind != "editorial") throw new ArgumentException("A suggestion is a hand-picked carousel.");
        await store.Stage(book =>
        {
            if (book.Suggestions.RemoveAll(x => x.Id == id) == 0) throw new KeyNotFoundException();
        }, token);
        return await carousels.Save(null, draft, token, Origin);
    }
}
