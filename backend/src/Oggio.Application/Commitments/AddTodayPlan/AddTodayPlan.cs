using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed record AddTodayPlan(string Id, string? EventId) : IRequest<TodayPlanAnswer>, IValidatable
{
    public bool Valid => EventId is { Length: > 0 and <= 80 };
}

public enum TodayPlanOutcome { Created, Existing, Clash, Gone }

// A clash carries the plan in the way. Gone means the outing is known but is no longer a pick today.
public sealed record TodayPlanAnswer(TodayPlanOutcome Outcome, TodayPlan? Plan = null, Commitment? Weekly = null);
