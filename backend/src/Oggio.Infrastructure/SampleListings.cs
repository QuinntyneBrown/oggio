using Oggio.Domain;
using Oggio.Application;
namespace Oggio.Infrastructure;

public class SampleListings(TimeProvider clock) : IListings
{
    public Task<Listing[]> Read(CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
        var day = TimeZoneInfo.ConvertTime(now, zone).Date;
        var events = new List<Listing>();
        for (var i = 0; i < 30; i++)
        {
            var start = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(day.AddDays(i).AddHours(11), zone));
            events.Add(new("Family splash", start, start.AddHours(1), "Community pool", 43.66, -79.38, "https://example.org/swimming", 0, 0, 99, ["Swimming"], now, Sample: true));
            events.Add(new("Songs in the park", start.AddHours(5), start.AddHours(6), "Village green", 43.65, -79.39, "https://example.org/music", 0, 0, 99, ["Music"], now, Sample: true));
        }
        return Task.FromResult(events.ToArray());
    }
}
