using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed record GetTodayPlans(string Id) : IRequest<TodayPlan[]>;
