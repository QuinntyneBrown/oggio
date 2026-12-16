using MediatR;

namespace Oggio.Application.Households;

// A common operation name keeps the type of choice out of logs and traces.
public sealed record RecordChoice(string Id, string? ListingId = null, DateOnly? Date = null) : IRequest;
