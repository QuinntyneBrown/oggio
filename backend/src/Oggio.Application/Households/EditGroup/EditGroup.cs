using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed record EditGroup(string Id, HouseholdEdit Answer, bool Setup = false) : IRequest<Journey>;
