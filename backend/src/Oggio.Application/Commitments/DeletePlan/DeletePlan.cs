using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed record DeletePlan(string Id, Guid Key) : IRequest;
