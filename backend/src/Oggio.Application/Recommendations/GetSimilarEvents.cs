using MediatR;
using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Application.Recommendations;

/// <param name="Household">The household that asks, if a browser sent one.</param>
public sealed record GetSimilarEvents(string ShortId, int Limit, string? Household) : IRequest<SimilarEventsFile?>;

public sealed class GetSimilarEventsHandler(SimilarEvents similar, IListings listings, IEventDetailStore details, IScores scores,
    IHouseholds homes, ITravel travel, Catalog catalog, TimeProvider clock) : IRequestHandler<GetSimilarEvents, SimilarEventsFile?>
{
    public async Task<SimilarEventsFile?> Handle(GetSimilarEvents request, CancellationToken token)
    {
        var sources = new SimilarEventSources(listings, details, scores);
        // Until setup is finished a household has no rules, so it gets a visitor's suggestions (L2-322 criterion 6).
        return request.Household is { } id && await homes.Find(id, token) is { ResumeKey: null, Home: { } home } family
            ? await similar.ForHousehold(request.ShortId, request.Limit, sources, events => Fits(family, home, events), token)
            : await similar.ForVisitor(request.ShortId, request.Limit, sources, token);
    }

    // The one filter behind every other suggestion (L2-309), as Today's carousels use it.
    private IEnumerable<SimilarEvent> Fits(Household family, Place home, IEnumerable<SimilarEvent> events)
    {
        var walk = family.Answer("cars") == "None";
        var buffers = family.Plans.ToDictionary(plan => plan.Id, plan => travel.PlanBuffer(home, plan.Where, walk));
        var faith = catalog.Faiths.GetValueOrDefault(family.Answer("faith") ?? "");
        var known = new Dictionary<Listing, SimilarEvent>(ReferenceEqualityComparer.Instance);
        foreach (var one in events) known[one.Item] = one;
        return Ranking.ForCarousel(family, clock.GetUtcNow(), known.Keys.Select(item => new Candidate(item, travel.Minutes(home, item, walk))),
                buffers, faith, sitter: false)
            // L2-127: a poorly scored event stays for a household that shares its interest or planned it.
            .Where(one => known[one.Event].Score is not < SimilarEvents.WorthTheTrip || one.MatchInterest != null || one.TodayPlanId != null)
            .Select(one => known[one.Event]);
    }
}
