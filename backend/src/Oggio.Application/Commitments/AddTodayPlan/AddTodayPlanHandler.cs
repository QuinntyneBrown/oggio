using MediatR;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed class AddTodayPlanHandler(IHouseholds store, IListings listings, ITravel travel, TimeProvider clock,
    Catalog catalog, IScores scores) : IRequestHandler<AddTodayPlan, TodayPlanAnswer>
{
    public async Task<TodayPlanAnswer> Handle(AddTodayPlan request, CancellationToken token)
    {
        var family = await store.Require(request.Id, token);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var planned = family.TodayPlansOn(today);
        if (planned.FirstOrDefault(plan => plan.EventId == request.EventId) is { } existing)
            return new(TodayPlanOutcome.Existing, existing);

        var events = await listings.Read(token);
        var item = events.FirstOrDefault(e => e.End > now.AddDays(-1) && e.Start < now.AddDays(2) &&
            TodayPlan.EventIdOf(e) == request.EventId) ?? throw new KeyNotFoundException();
        var saved = Schedule.ActiveSelection(family, today, now);
        var end = item.UnknownEnd ? item.Start.AddMinutes(60) : item.End;
        var minutes = Schedule.RetainedMinutes(saved, item)
            ?? travel.Minutes(family.ReadyHome(), item, family.Answer("cars") == "None");
        var leave = item.Start.AddMinutes(-minutes);
        var back = end.AddMinutes(minutes);
        if (leave < now || DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(item.Start, zone).DateTime) != today)
            return new(TodayPlanOutcome.Gone);
        if (Ranking.WeeklyClash(family.Plans, Schedule.Buffers(family, travel, saved), zone, leave, back) is { } weekly)
            return new(TodayPlanOutcome.Clash, Weekly: weekly);
        var mixed = await scores.Mixed(events, token);
        Pick? Chosen(Household home) => Schedule.Build(home, events, travel, now, 1, catalog,
            merged: listings.IsMerged, mixed: mixed)[0].Picks.FirstOrDefault(pick => pick.Id == request.EventId);
        // The visitor may hold picks chosen before another plan was added. Those clash instead of expiring.
        var pick = Chosen(family) ?? Chosen(family with { TodayPlans = [] });
        if (pick == null) return new(TodayPlanOutcome.Gone);
        if (planned.Length >= TodayPlan.Limit)
            throw new ArgumentException($"You can add up to {TodayPlan.Limit} outings to today’s plans.");

        if (Ranking.TodayClash(planned, item, leave, back) is { } clash)
            return new(TodayPlanOutcome.Clash, clash);
        var plan = new TodayPlan(Guid.NewGuid(), item.Title, item.Venue, today,
            TimeZoneInfo.ConvertTime(item.Start, zone), TimeZoneInfo.ConvertTime(end, zone),
            request.EventId!, item.Url, pick.Minutes);
        await store.Save(request.Id, family with { TodayPlans = [.. planned, plan] }, token);
        return new(TodayPlanOutcome.Created, plan);
    }
}
