using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed record SaveStep(string Id, string Key, string[] Values, bool ReturnToHousehold = false) : IRequest<Journey>, IValidatable
{
    public bool Valid => Values is { Length: <= 50 } && Values.All(x => x is { Length: <= 100 });
}
