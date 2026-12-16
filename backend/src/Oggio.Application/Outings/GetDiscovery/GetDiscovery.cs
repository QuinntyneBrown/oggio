using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed record GetDiscovery(string Id, int Days) : IRequest<DiscoveryWindow>;

public sealed record DiscoveryWindow(DateTimeOffset AsOf, int Days, string TimeZone, string Travel,
    int TravelLimit, int CheckedCount, DiscoveryEvent[] Events, bool AwaitingCalendars = false);

// Return only public facts and the necessary local travel and verification information.
// A search never needs the household's names, ages, faith, coordinates or commitments.
public sealed record DiscoveryEvent(string Title, string Venue, string Url, DateTimeOffset Start, DateTimeOffset? End,
    int Minutes, decimal? Price, string? Category, string[] Interests, string? Audience,
    string? Provider, bool VerifiedToday, string Confidence, int MinAge, int MaxAge,
    string Id = "", PublicScore? Score = null);
