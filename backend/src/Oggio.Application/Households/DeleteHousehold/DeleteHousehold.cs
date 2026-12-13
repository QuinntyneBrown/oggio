using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed record DeleteHousehold(string Id) : ICommand<Unit>;
