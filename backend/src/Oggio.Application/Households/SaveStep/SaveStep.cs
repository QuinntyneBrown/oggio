using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed record SaveStep(string Id, string Key, string[] Values, bool ReturnToHousehold = false) : ICommand<Journey>, IValidatable
{
    public bool Valid => Values is { Length: <= 50 } && Values.All(x => x is { Length: <= 100 });
}
