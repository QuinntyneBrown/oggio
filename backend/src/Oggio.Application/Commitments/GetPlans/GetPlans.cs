using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed record GetPlans(string Id) : IRequest<Commitment[]>;
