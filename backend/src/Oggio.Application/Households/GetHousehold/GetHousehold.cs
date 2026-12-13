using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed record GetHousehold(string Id) : IQuery<Journey>;
