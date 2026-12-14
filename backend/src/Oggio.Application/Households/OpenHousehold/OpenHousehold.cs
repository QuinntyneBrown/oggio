using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed record OpenHousehold(string? Existing, string Candidate) : IRequest<Session>;
