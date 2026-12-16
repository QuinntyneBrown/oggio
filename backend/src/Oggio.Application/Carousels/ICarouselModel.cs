using Oggio.Domain;

namespace Oggio.Application.Carousels;

// The only event data a model request may hold (L2-149). No member describes a household or an admin.
public sealed record CarouselFacts(string Id, string Title, string Venue, DateTimeOffset Start, DateTimeOffset? End,
    int MinAge, int MaxAge, decimal? Price, string[] Interests, int? Score)
{
    public static CarouselFacts From(Listing listing, int? score) => new(Verification.EventId(listing), listing.Title,
        listing.Venue, listing.Start, listing.UnknownEnd ? null : listing.End, listing.MinAge, listing.MaxAge,
        listing.Price, listing.Interests, score);
}

public interface ICarouselModel
{
    // False when configuration switches the model off.
    bool Available { get; }

    // The model's reply as text, or null when it gave none. CarouselAdvisor alone reads it.
    Task<string?> Propose(IReadOnlyList<CarouselFacts> facts, IReadOnlyList<string> existingTitles,
        CancellationToken token);

    // Events that fit a carousel's title and note, best first, as text.
    Task<string?> Match(string title, string note, IReadOnlyList<CarouselFacts> facts, CancellationToken token);
}

public sealed class NoCarouselModel : ICarouselModel
{
    public bool Available => false;
    public Task<string?> Propose(IReadOnlyList<CarouselFacts> facts, IReadOnlyList<string> existingTitles,
        CancellationToken token) => Task.FromResult<string?>(null);
    public Task<string?> Match(string title, string note, IReadOnlyList<CarouselFacts> facts, CancellationToken token) =>
        Task.FromResult<string?>(null);
}

// The monthly allowance of model calls, shared with scoring (L2-134). Scoring keeps priority.
public interface IModelBudget
{
    Task<bool> Spent(CancellationToken token);
    Task Record(int calls, CancellationToken token);
}
