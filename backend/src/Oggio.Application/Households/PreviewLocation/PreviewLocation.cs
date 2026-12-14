using MediatR;

namespace Oggio.Application.Households;

public sealed record PreviewLocation(string Id, string[] Coordinates) : IRequest<string?>, IValidatable
{
    public bool Valid => Coordinates is { Length: 3 } && Coordinates.All(value => value is { Length: > 0 and <= 100 });
}
