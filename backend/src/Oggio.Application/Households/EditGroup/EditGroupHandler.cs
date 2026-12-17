using MediatR;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class EditGroupHandler(IHouseholds store, Catalog data, IListings listings, ITravel travel,
    TimeProvider clock, IScores scores) : IRequestHandler<EditGroup, Journey>
{
    public async Task<Journey> Handle(EditGroup request, CancellationToken token)
    {
        var current = await store.Require(request.Id, token);
        if (request.Setup)
        {
            var saved = Onboarding.SaveGroup(current, request.Answer, data);
            await store.Save(request.Id, saved, Onboarding.Moved(current, request.Answer, saved), token);
            return Onboarding.SetupView(saved, data);
        }
        var changed = Onboarding.Edit(current, request.Answer, data) with { Undo = null };
        var now = clock.GetUtcNow();
        if (current.Today?.Active(now) != true)
        {
            // Capture once, before the first edit. Later edits in the same day keep that selection.
            TodaySelection? selection = null;
            if (current.ResumeKey == null)
            {
                var events = await listings.Read(token);
                selection = Schedule.Selection(current, events, travel, now, data, listings.IsMerged,
                    await scores.Mixed(events, token));
            }
            changed = changed with { Today = listings.AwaitingSources && selection?.Events.Length == 0 ? null : selection };
        }
        await store.Save(request.Id, changed, Onboarding.Moved(current, request.Answer, changed), token);
        return Onboarding.SetupView(changed, data);
    }
}
