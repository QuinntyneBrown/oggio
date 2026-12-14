using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed record SavePlan(string Id, Guid? Key, PlanInput Input) : IRequest<Commitment>;
