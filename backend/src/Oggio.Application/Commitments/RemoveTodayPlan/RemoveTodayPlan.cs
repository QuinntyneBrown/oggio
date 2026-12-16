using MediatR;

namespace Oggio.Application.Commitments;

public sealed record RemoveTodayPlan(string Id, Guid Key) : IRequest;
