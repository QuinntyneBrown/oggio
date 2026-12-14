using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class PreviewLocationHandler(IHouseholds store, Catalog data) : IRequestHandler<PreviewLocation, string?>
{
    public async Task<string?> Handle(PreviewLocation request, CancellationToken token)
    {
        await store.Require(request.Id, token);
        return Place.Resolve(request.Coordinates, data).NearestCity(data);
    }
}
