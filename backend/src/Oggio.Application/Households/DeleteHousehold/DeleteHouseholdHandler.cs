using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class DeleteHouseholdHandler(IHouseholds store) : IRequestHandler<DeleteHousehold>
{
    public async Task Handle(DeleteHousehold request, CancellationToken token)
    {
        if (!await store.Delete(request.Id, token)) throw new UnauthorizedAccessException();
    }
}
