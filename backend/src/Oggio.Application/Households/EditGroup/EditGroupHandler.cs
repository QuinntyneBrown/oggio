using MediatR;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class EditGroupHandler(IHouseholds store, Catalog data, IListings listings, ITravel travel,
    TimeProvider clock) : IRequestHandler<EditGroup, Journey>
{
    public async Task<Journey> Handle(EditGroup request, CancellationToken token)
    {
        var current = await store.Require(request.Id, token);
        if (request.Setup)
        {
            var saved = Onboarding.SaveGroup(current, request.Answer, data);
            await store.Save(request.Id, saved, token);
            return Onboarding.SetupView(saved, data);
        }
        var changed = Onboarding.Edit(current, request.Answer, data);
        var now = clock.GetUtcNow();
        if (current.Today?.Active(now) != true)
        {
            // Capture once, before the first edit. Later edits in the same day keep that selection.
            var selection = current.ResumeKey == null
                ? Schedule.Selection(current, await listings.Read(token), travel, now, data, listings.IsMerged)
                : null;
            changed = changed with { Today = listings.AwaitingCalendars && selection?.Events.Length == 0 ? null : selection };
        }
        await store.Save(request.Id, changed, token);
        return Onboarding.SetupView(changed, data);
    }
}
