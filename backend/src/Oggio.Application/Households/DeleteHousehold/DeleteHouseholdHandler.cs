using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class DeleteHouseholdHandler(IHouseholds store) : ICommandHandler<DeleteHousehold, Unit>
{
    public async ValueTask<Unit> Handle(DeleteHousehold request, CancellationToken token)
    {
        await store.Delete(request.Id, token); return Unit.Value;
    }
}
