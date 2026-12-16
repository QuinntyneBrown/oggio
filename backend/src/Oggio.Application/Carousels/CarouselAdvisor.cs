using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Oggio.Application.Carousels;

public sealed record ProposedEvent(string Id, string Reason);
public sealed record Proposal(string Title, string Note, string Size, string Reason, ProposedEvent[] Events);
// A carousel or an earlier suggestion that a new proposal must not repeat.
public sealed record Theme(string Title, IReadOnlyCollection<string> EventIds);
// Unavailable means no usable reply: switched off, over budget, unreachable, too slow or invalid.
public sealed record Advice(bool Available, Proposal[] Proposals, int Dropped, int Calls)
{
    public static Advice Unavailable(int calls = 0, int dropped = 0) => new(false, [], dropped, calls);
}

public sealed record MatchAdvice(bool Available, ProposedEvent[] Events, int Calls);
public sealed record MatchReply(SuggestedEvent[]? Events);

// The fixed shape of a reply. Any other member makes the whole reply invalid.
public sealed record SuggestionReply(SuggestedTheme[]? Suggestions);
public sealed record SuggestedTheme(string? Title, string? Note, string? Size, string? Reason, SuggestedEvent[]? Events);
public sealed record SuggestedEvent(string? Id, string? Reason);

public static partial class CarouselText
{
    public const int Title = 40, Note = 80, Reason = 160;

    // Model text is stored and shown as plain text. Links, addresses, numbers to call, markup and
    // placeholders are refused (L2-149 criterion 3).
    public static bool Safe(string text) => !text.Any(char.IsControl) && !Unsafe().IsMatch(text);

    public static string? Bounded(string? text, int most, bool required)
    {
        var value = text?.Trim() ?? "";
        if (value.Length > most || !Safe(value) || required && value.Length == 0) return null;
        return value;
    }

    [GeneratedRegex(@"[<>{}@]|://|www\.|\b[\w-]+\.[a-z]{2,}\b|(?:mailto|javascript|data):|(?:\+?\d[\s().-]*){7,}",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Unsafe();
}

// The single path to the model. Callers receive validated proposals only.
public sealed class CarouselAdvisor(ICarouselModel model, IModelBudget budget, ILogger<CarouselAdvisor> logger)
{
    public const int MostProposals = 5, FewestEvents = 3, MostEvents = 12;
    private static readonly JsonSerializerOptions Strict = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 8
    };

    public bool Available => model.Available;

    public async Task<Advice> Propose(IReadOnlyList<CarouselFacts> facts, IReadOnlyList<Theme> covered,
        IReadOnlyList<Theme> dismissed, int most, CancellationToken token)
    {
        if (!model.Available) return Advice.Unavailable();
        most = Math.Min(most, MostProposals);
        if (most <= 0 || facts.Count < FewestEvents) return new(true, [], 0, 0);
        if (await budget.Spent(token))
        {
            logger.LogWarning("Monthly model budget reached. Carousel suggestions skipped.");
            return Advice.Unavailable();
        }

        string? reply = null;
        try
        {
            reply = await model.Propose(facts, [.. covered.Select(theme => theme.Title)], token);
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException)
        {
            // Event text and the reply stay out of the log.
            logger.LogWarning("Carousel model unavailable: {Kind}.", error.GetType().Name);
        }
        await budget.Record(1, CancellationToken.None);
        if (reply == null || Read(reply) is not { } themes) return Advice.Unavailable(1);

        var known = facts.Select(fact => fact.Id).ToHashSet(StringComparer.Ordinal);
        var valid = themes.Select(theme => Valid(theme, known)).OfType<Proposal>().ToList();
        var dropped = themes.Length - valid.Count;
        // Proposals were made and none passed the checks: a failure, not "nothing new".
        if (themes.Length > 0 && valid.Count == 0) return Advice.Unavailable(1, dropped);

        var kept = new List<Proposal>();
        var taken = covered.Concat(dismissed).ToList();
        foreach (var proposal in valid)
        {
            var theme = new Theme(proposal.Title, [.. proposal.Events.Select(e => e.Id)]);
            if (kept.Count >= most || taken.Any(other => Same(theme, other))) continue;
            kept.Add(proposal);
            taken.Add(theme);
        }
        return new(true, [.. kept], themes.Length - kept.Count, 1);
    }

    // Events for one title and note, with the same checks as a proposal (L2-148, L2-149).
    public async Task<MatchAdvice> Match(string title, string note, IReadOnlyList<CarouselFacts> facts, int most,
        CancellationToken token)
    {
        var none = new MatchAdvice(false, [], 0);
        if (!model.Available) return none;
        if (await budget.Spent(token))
        {
            logger.LogWarning("Monthly model budget reached. Carousel suggestions skipped.");
            return none;
        }

        string? reply = null;
        try { reply = await model.Match(title, note, facts, token); }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException)
        {
            logger.LogWarning("Carousel model unavailable: {Kind}.", error.GetType().Name);
        }
        await budget.Record(1, CancellationToken.None);
        SuggestedEvent[]? events = null;
        try
        {
            if (reply != null) events = JsonSerializer.Deserialize<MatchReply>(reply, Strict)?.Events;
        }
        catch (JsonException) { }
        if (events == null) return none with { Calls = 1 };
        var known = facts.Select(fact => fact.Id).ToHashSet(StringComparer.Ordinal);
        var valid = Events(events, known, most);
        // Events were named and none passed the checks: a failure, not "nothing fits".
        return events.Length > 0 && valid.Length == 0 ? none with { Calls = 1 } : new(true, valid, 1);
    }

    private static ProposedEvent[] Events(IEnumerable<SuggestedEvent> events, HashSet<string> known, int most) =>
        [.. events
            .Where(e => e?.Id != null && known.Contains(e.Id))
            .Select(e => (e!.Id!, Reason: CarouselText.Bounded(e.Reason, CarouselText.Reason, required: true)))
            .Where(e => e.Reason != null)
            .DistinctBy(e => e.Item1)
            .Take(most)
            .Select(e => new ProposedEvent(e.Item1, e.Reason!))];

    private static SuggestedTheme[]? Read(string reply)
    {
        try
        {
            return JsonSerializer.Deserialize<SuggestionReply>(reply, Strict)?.Suggestions is { } themes &&
                themes.All(theme => theme != null) ? themes : null;
        }
        catch (JsonException) { return null; }
    }

    private static Proposal? Valid(SuggestedTheme theme, HashSet<string> known)
    {
        var title = CarouselText.Bounded(theme.Title, CarouselText.Title, required: true);
        var note = CarouselText.Bounded(theme.Note, CarouselText.Note, required: false);
        var reason = CarouselText.Bounded(theme.Reason, CarouselText.Reason, required: true);
        if (title == null || note == null || reason == null || theme.Size is not ("standard" or "wide")) return null;
        // An event the catalogue does not hold, or one with an unusable reason, is left out.
        var events = Events(theme.Events ?? [], known, MostEvents);
        return events.Length < FewestEvents ? null : new(title, note, theme.Size, reason, events);
    }

    // The same title, or more than half of the proposal's events (L2-147 criterion 6).
    public static bool Same(Theme proposal, Theme other) =>
        string.Equals(proposal.Title.Trim(), other.Title.Trim(), StringComparison.OrdinalIgnoreCase) ||
        proposal.EventIds.Count > 0 && proposal.EventIds.Intersect(other.EventIds).Count() * 2 > proposal.EventIds.Count;
}
