using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed class GetDiscoveryHandler(IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock,
    Catalog catalog) : IRequestHandler<GetDiscovery, DiscoveryWindow>
{
    public async Task<DiscoveryWindow> Handle(GetDiscovery request, CancellationToken token)
    {
        if (request.Days is not (7 or 30)) throw new ArgumentException("Choose 7 or 30 days.");
        // Ahead and its search look past today's one-off plans (L2-241).
        var family = await homes.Require(request.Id, token) with { TodayPlans = [] };
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        DateTimeOffset Local(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone);
        var events = await listings.Read(token);
        var now = clock.GetUtcNow();
        var days = Schedule.Options(family, events, travel, now, request.Days, catalog, listings.IsMerged);
        var results = new List<DiscoveryEvent>();
        var screened = 0;
        foreach (var day in days)
        {
            token.ThrowIfCancellationRequested();
            screened += day.CheckedCount;
            foreach (var fit in day.Eligible)
            {
                var item = fit.Event;
                results.Add(new(item.Title, item.Venue, item.Url, Local(item.Start), item.UnknownEnd ? null : Local(item.End),
                    fit.Minutes, item.Price, item.Category, item.Interests, item.Audience, item.Provider,
                    fit.VerifiedToday, fit.Confidence, item.MinAge, item.MaxAge, Verification.EventId(item)));
            }
        }
        return new(Local(now), request.Days, zone.Id, family.Answer("cars") == "None" ? "walk" : "drive",
            family.TravelLimit(), screened, results.ToArray(), listings.AwaitingCalendars);
    }
}
