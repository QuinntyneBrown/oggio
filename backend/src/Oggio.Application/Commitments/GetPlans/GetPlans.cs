using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed record GetPlans(string Id) : IQuery<Commitment[]>;
