using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed record GetToday(string Id) : IRequest<OutingDay>;
