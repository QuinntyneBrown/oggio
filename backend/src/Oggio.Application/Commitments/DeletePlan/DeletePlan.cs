using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed record DeletePlan(string Id, Guid Key) : ICommand<Unit>;
