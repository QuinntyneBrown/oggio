using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed record GetHousehold(string Id) : IRequest<Journey>;
