using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class RecordChoiceHandler(IHouseholds store, IListings listings, TimeProvider clock)
    : IRequestHandler<RecordChoice>
{
    public async Task Handle(RecordChoice request, CancellationToken token)
    {
        var family = await store.Require(request.Id, token);
        var now = clock.GetUtcNow();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        Household updated;
        if (request is { ListingId: { } id, Date: null })
        {
            if (family.Saved.Any(item => item.ListingId == id)) return;
            var events = await listings.Read(token);
            if (!events.Any(item => (item.UnknownEnd ? item.Start.AddHours(1) : item.End) > now &&
                TodayPlan.EventIdOf(item) == id)) throw new KeyNotFoundException();
            // Newest first, even when the clock has not advanced between requests.
            updated = family with { Saved = [new(id, now), .. family.Saved.Take(SavedEvent.Limit - 1)] };
        }
        else if (request is { Date: { } date, ListingId: null } &&
            today.DayNumber - date.DayNumber is >= 0 and < SitterBooking.RetentionDays)
        {
            if (family.SitterBookings.Any(item => item.Date == date)) return;
            updated = family with
            {
                SitterBookings = [new(date, now), .. family.ActiveBookings(today).Take(SitterBooking.Limit - 1)]
            };
        }
        else throw new ArgumentException("Choose today or a date in the past 59 days.");
        await store.Save(request.Id, updated, token);
    }
}
