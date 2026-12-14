using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class DeleteHouseholdHandler(IHouseholds store) : ICommandHandler<DeleteHousehold, Unit>
{
    public async ValueTask<Unit> Handle(DeleteHousehold request, CancellationToken token)
    {
        if (!await store.Delete(request.Id, token)) throw new UnauthorizedAccessException();
        return Unit.Value;
    }
}
