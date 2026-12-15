using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

/// <param name="Spend">
/// Called only when a household would be created, so reopening one is free. It returns null when the
/// client may create one now, and otherwise how long to wait.
/// </param>
public sealed record OpenHousehold(string? Existing, string Candidate, Func<TimeSpan?>? Spend = null) : IRequest<Session>;
